# MunPath Email OTP Background Worker Documentation

## Introduction

The MunPath Email OTP system sends email verification codes to newly registered users. Instead of sending the email inside the registration request (which would make the user wait on the SMTP server), the app places the email on an **in-memory queue** and a **background worker** sends it asynchronously.

**Benefits**

- Registration responds quickly, because it does not wait for SMTP.
- A slow or failing SMTP server does not block or crash the request.
- Failed sends are retried automatically (up to 3 attempts with backoff).
- Responsibilities are separated: queueing, background processing and sending each live in their own class.

> **Note:** The queue is in memory. Emails still waiting in the queue are lost if the application restarts. For OTPs this is acceptable, since the user can request a new code.

---

## Architecture Overview

### Components

| Component | Type | Lifetime | Responsibility |
|---|---|---|---|
| `AuthService` | Service | Scoped | Registers the user, generates the OTP, queues the email |
| `IEmailQueue` | Interface | n/a | Contract used by producers to enqueue emails |
| `EmailQueueService` | Class | Singleton | Holds the channel of pending `EmailJob`s |
| `EmailJob` | Model | n/a | Data for one email (`To`, `Subject`, `Body`) |
| `EmailBackgroundService` | Hosted service | Singleton | Reads jobs from the queue and sends them, with retry |
| `IEmailSender` | Interface | n/a | Contract for actually sending an email |
| `SmtpEmailSender` | Class | Scoped | Sends the email through MailKit over SMTP |

### Flow

1. User submits the sign-up form.
2. `AuthService.RegisterAsync` saves the user and the hashed OTP record.
3. `AuthService` calls `IEmailQueue.QueueEmail(...)`, which writes an `EmailJob` to the channel and returns immediately.
4. The API responds: "Registration successful. Please check your email."
5. `EmailBackgroundService` (always running) reads the job from the channel.
6. For each job, the worker creates a DI scope and resolves `IEmailSender`.
7. `SmtpEmailSender.SendAsync` connects to the SMTP server and delivers the email.
8. If sending fails, the worker retries up to 3 times (waiting 2 s, then 4 s), then logs an error.

```text
Controller -> AuthService -> IEmailQueue (Channel) -> EmailBackgroundService -> IEmailSender (SMTP) -> User inbox
   (request)                    (instant)                 (background)              (MailKit)
```

---

## Step 1: Create the `EmailJob` Model

A simple data object representing one email to send.

```csharp
namespace MunPath.Models.EmailVerification;

public class EmailJob
{
    public string To { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
}
```

> Use whichever namespace your project already uses for `EmailJob` (e.g. `MunPathProject.Models.EmailVerification`) and keep it consistent across files.

---

## Step 2: Define the Interfaces

Two interfaces keep **queueing** and **sending** separate.

```csharp
namespace MunPath.Services.Email;

public interface IEmailQueue
{
    void QueueEmail(string to, string subject, string body);
}

public interface IEmailSender
{
    Task SendAsync(
        string to,
        string subject,
        string body,
        CancellationToken cancellationToken = default);
}
```

| Interface | Used by | Purpose |
|---|---|---|
| `IEmailQueue` | `AuthService` (producer) | Add an email to the queue |
| `IEmailSender` | `EmailBackgroundService` (consumer) | Actually deliver an email |

> **Common mistake:** Do not put `SendOtpAsync` or `NotImplementedException` stubs on `IEmailQueue`. A queue only queues. Sending belongs to `IEmailSender`.

---

## Step 3: Implement the Queue (`EmailQueueService`)

The queue uses `System.Threading.Channels`, which lets the worker **wait** for new jobs instead of polling.

```csharp
using System.Threading.Channels;
using MunPath.Models.EmailVerification;

namespace MunPath.Services.Email;

public sealed class EmailQueueService : IEmailQueue
{
    private readonly Channel<EmailJob> _channel =
        Channel.CreateUnbounded<EmailJob>();

    public void QueueEmail(string to, string subject, string body) =>
        _channel.Writer.TryWrite(new EmailJob
        {
            To = to,
            Subject = subject,
            Body = body
        });

    public IAsyncEnumerable<EmailJob> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
```

**How it works**

- `QueueEmail` writes a job with `TryWrite`. On an unbounded channel this never blocks and always succeeds.
- `ReadAllAsync` returns a stream the worker consumes with `await foreach`. It waits efficiently when the queue is empty and stops cleanly on shutdown.

---

## Step 4: Implement the Email Sender (`SmtpEmailSender`)

This class contains the MailKit code that talks to the SMTP server. It reads its settings from configuration, so **no credentials appear in the code**.

```csharp
using MailKit.Security;
using MimeKit;

namespace MunPath.Services.Email;

public sealed class SmtpEmailSender(IConfiguration configuration) : IEmailSender
{
    public async Task SendAsync(
        string to,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        var host = configuration["EmailSettings:Host"]
            ?? throw new InvalidOperationException("EmailSettings:Host is missing.");
        var port = configuration.GetValue<int?>("EmailSettings:Port")
            ?? throw new InvalidOperationException("EmailSettings:Port is missing.");
        var email = configuration["EmailSettings:Email"]
            ?? throw new InvalidOperationException("EmailSettings:Email is missing.");
        var password = configuration["EmailSettings:AppPassword"]
            ?? throw new InvalidOperationException("EmailSettings:AppPassword is missing.");

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("MunPath", email));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var smtp = new MailKit.Net.Smtp.SmtpClient();
        await smtp.ConnectAsync(host, port, SecureSocketOptions.StartTls, cancellationToken);
        await smtp.AuthenticateAsync(email, password, cancellationToken);
        await smtp.SendAsync(message, cancellationToken);
        await smtp.DisconnectAsync(true, cancellationToken);
    }
}
```

**Notes**

- `StartTls` is correct for port **587**. For port **465**, use `SecureSocketOptions.SslOnConnect`.
- Do **not** add `using MailKit;` in files that use your own interfaces. MailKit defines its own `IMailService`, which causes confusing "does not contain a definition" errors.
- Do not leave `NotImplementedException` stubs in this class.

---

## Step 5: Implement the Background Worker (`EmailBackgroundService`)

The worker runs for the lifetime of the app, reads jobs from the queue and sends each one with retry.

```csharp
using MunPath.Models.EmailVerification;

namespace MunPath.Services.Email;

public sealed class EmailBackgroundService : BackgroundService
{
    private const int MaxAttempts = 3;

    private readonly EmailQueueService _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EmailBackgroundService> _logger;

    public EmailBackgroundService(
        EmailQueueService queue,
        IServiceScopeFactory scopeFactory,
        ILogger<EmailBackgroundService> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in _queue.ReadAllAsync(stoppingToken))
        {
            await SendWithRetryAsync(job, stoppingToken);
        }
    }

    private async Task SendWithRetryAsync(EmailJob job, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

                await emailSender.SendAsync(job.To, job.Subject, job.Body, cancellationToken);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw; // app is shutting down
            }
            catch (Exception ex) when (attempt < MaxAttempts)
            {
                _logger.LogWarning(ex,
                    "Email send attempt {Attempt} failed for {To}; retrying",
                    attempt, job.To);

                await Task.Delay(TimeSpan.FromSeconds(attempt * 2), cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Email delivery failed after {Attempt} attempts for {To}",
                    attempt, job.To);
            }
        }
    }
}
```

### Why these design choices?

| Choice | Reason |
|---|---|
| `IServiceScopeFactory` instead of injecting `IEmailSender` | A hosted service is a **singleton**; `IEmailSender` is **scoped**. Injecting it directly causes a captive-dependency error. A new scope is created per attempt. |
| `await foreach` over the channel | The worker sleeps until a job arrives. No polling, no 1-second delays. |
| Retry loop with backoff | Handles temporary SMTP failures (waits 2 s, then 4 s). |
| `catch ... when (attempt < MaxAttempts)` | Retries on early failures and only logs an error on the final one. |
| Rethrow `OperationCanceledException` on shutdown | Lets the app stop cleanly. |
| Per-job try/catch | One failing email never stops the worker from processing later ones. |

---

## Step 6: Queue the Email from `AuthService`

In `RegisterAsync`, after the verification record is saved, queue the email.

```csharp
string otp = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

var secretKey = _configuration["Otp:HashKey"]
    ?? throw new InvalidOperationException("Otp:HashKey is missing from configuration.");

string otpHash = Convert.ToHexString(
    HMACSHA256.HashData(
        Encoding.UTF8.GetBytes(secretKey),
        Encoding.UTF8.GetBytes(otp)));

var verification = new EmailVerificationModel
{
    User = user,
    OtpHash = otpHash,
    ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10),
    CreatedAtUtc = DateTime.UtcNow,
    IsUsed = false,
    Attempts = 0
};

_context.Users.Add(user);
_context.EmailVerifications.Add(verification);
await _context.SaveChangesAsync();

_emailQueue.QueueEmail(
    request.Email,
    "Your MunPath verification code",
    $"Your verification code is {otp}. It expires in 10 minutes.");
```

**Important points**

- `QueueEmail` is **synchronous** (`void`). Do not `await` it.
- Queue the email **after** `SaveChangesAsync`, so a code is only sent once it is stored.
- Only the **HMAC hash** of the OTP is saved in the database. The plain OTP exists only in memory and in the email.
- Saving the user and the verification in a single `SaveChangesAsync` keeps registration atomic. (This assumes `EmailVerificationModel` has a `User` navigation property; otherwise use `UserId = user.Id` inside a transaction.)

---

## Step 7: Register Everything in `Program.cs`

```csharp
using MunPath.Services.Email;

// Queue: one shared instance for producers and the worker
builder.Services.AddSingleton<EmailQueueService>();
builder.Services.AddSingleton<IEmailQueue>(sp => sp.GetRequiredService<EmailQueueService>());

// Sender: scoped, resolved by the worker per attempt
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();

// Background worker
builder.Services.AddHostedService<EmailBackgroundService>();
```

> **Critical:** `EmailQueueService` must be a **singleton**, and `IEmailQueue` must resolve to **that same instance**. If they are separate instances, `AuthService` writes to one queue and the worker reads from another, so no email is ever sent.

---

## Step 8: Configure Settings and Secrets

The code reads these keys. **Never hardcode real values in C# or commit them to git.**

| Key | Example | Notes |
|---|---|---|
| `EmailSettings:Host` | `smtp.gmail.com` | SMTP server |
| `EmailSettings:Port` | `587` | 587 = StartTLS |
| `EmailSettings:Email` | `youraddress@gmail.com` | Sender account |
| `EmailSettings:AppPassword` | *(secret)* | Gmail app password (requires 2-step verification) |
| `Otp:HashKey` | *(secret)* | Long random string used to HMAC the OTP |

### Local development: user secrets

Run in the project folder:

```bash
dotnet user-secrets init
dotnet user-secrets set "EmailSettings:Host" "smtp.gmail.com"
dotnet user-secrets set "EmailSettings:Port" "587"
dotnet user-secrets set "EmailSettings:Email" "youraddress@gmail.com"
dotnet user-secrets set "EmailSettings:AppPassword" "your-16-char-app-password"
dotnet user-secrets set "Otp:HashKey" "a-long-random-string"
```

### Production

Use environment variables (nested keys use a double underscore) or your host's secret store (e.g. Azure Key Vault):

```text
EmailSettings__Host=smtp.gmail.com
EmailSettings__Port=587
EmailSettings__Email=youraddress@gmail.com
EmailSettings__AppPassword=********
Otp__HashKey=********
```

### `appsettings.json` (non-secret values only)

```json
{
  "EmailSettings": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "Email": "youraddress@gmail.com"
  }
}
```

> Leave `AppPassword` and `HashKey` out of `appsettings.json`. If real credentials were ever committed, rotate them.

---

## Step 9: Verify the OTP (for reference)

`VerifyEmailAsync` completes the flow:

1. Validates the OTP format (exactly 6 digits).
2. Finds the user, and rejects if not found or already verified.
3. Loads the latest **unused** verification record.
4. Rejects (and marks used) if expired or if 5 or more attempts were made.
5. Hashes the submitted OTP with the same HMAC key.
6. Compares hashes with `CryptographicOperations.FixedTimeEquals` (safe against timing attacks).
7. On mismatch: increments `Attempts` (locks the code after 5).
8. On match: marks the code as used and sets `EmailVerified = true`.

---

## Testing the Flow

1. Run the app and register a new user with a real email address.
2. Confirm the API returns "Registration successful. Please check your email..." quickly.
3. Check the inbox (and spam folder) for the 6-digit code.
4. Call the verify endpoint with the code and confirm it returns success.
5. Watch the console/logs:
   - A successful send logs nothing.
   - A failed attempt logs a **warning** and retries.
   - After the third failure, an **error** is logged.

---

## Troubleshooting

| Symptom | Likely cause | Fix |
|---|---|---|
| `'IMailService' does not contain a definition for 'SendOtpAsync'` | `using MailKit;` is pulling in MailKit's own interface | Remove the using; use `IEmailSender` |
| `NotImplementedException` in the logs | Leftover auto-generated stubs | Delete the stubs; make interface and class match |
| `No service for type 'IEmailSender' has been registered` | Missing DI registration | Add `AddScoped<IEmailSender, SmtpEmailSender>()` |
| Startup error about scoped service in singleton | `IEmailSender` injected into the worker's constructor | Inject `IServiceScopeFactory` and create a scope |
| Registration works but no email and no logs | `IEmailQueue` and `EmailQueueService` are different instances | Register the interface via `GetRequiredService<EmailQueueService>()` |
| `EmailSettings:... is missing` | Secrets/config not set | Run the `user-secrets` commands or set environment variables |
| SMTP authentication fails (Gmail) | Normal password used | Create a Google **app password** |
| Connection or TLS error | Wrong port/security option | 587 + `StartTls`, or 465 + `SslOnConnect` |
| `QueueEmailAsync` not found in `AuthService` | Old async method removed | Call `QueueEmail(...)` without `await` |

---

## Known Limitations and Future Improvements

- **In-memory queue:** pending emails are lost on restart. For stronger guarantees, persist jobs in the database (outbox pattern) or use a message broker.
- **No resend endpoint:** add a `ResendOtpAsync` that invalidates old codes and creates a new verification record, so users with expired codes are not stuck.
- **Email normalization:** trim and lower-case emails on registration and verification, and add a unique index on `Email`.
- **Logging:** use an injected `ILogger` instead of `Console.WriteLine` in `AuthService`.
- **Rate limiting:** limit OTP requests per email/IP to prevent abuse.
- **HTML emails:** switch `TextPart("plain")` to `"html"` for a branded template.

---

## Summary

| Layer | Class | Role |
|---|---|---|
| Producer | `AuthService` | Creates OTP, saves hash, queues email |
| Queue | `EmailQueueService` (`IEmailQueue`) | Singleton channel holding pending jobs |
| Worker | `EmailBackgroundService` | Reads jobs, retries up to 3 times |
| Sender | `SmtpEmailSender` (`IEmailSender`) | Sends via MailKit using configured credentials |
| Config | User secrets / env vars | Holds host, credentials and OTP hash key |