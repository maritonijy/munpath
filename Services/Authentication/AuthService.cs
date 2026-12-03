using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.DTOs.Auth;
using MunPath.Mappers.SignUp;
using MunPath.Models.User;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using MunPathProject.DTOs.Auth;
using MunPath.Services.Email;
using munpath.DTOs.Auth;
using munpath.Models;
using MunPath.Models.EmailVerification;
using MunPath.Models.Admin;
using MunPath.Services.Admin;


namespace MunPath.Services.Auth
{
  public class AuthService : IAuthService
  {
    private readonly ApplicationDbContext _context;
    private readonly PasswordHasher<UserModel> _passwordHasher;
    private readonly IConfiguration _configuration;

    private readonly HttpClient _httpClient;
    private readonly IEmailQueue _emailQueue;
    private readonly AdminActivityLogger _activityLogger;

    public AuthService(ApplicationDbContext context, PasswordHasher<UserModel> passwordHasher, IConfiguration configuration, HttpClient httpClient, IEmailQueue emailQueue, AdminActivityLogger activityLogger)
    {
      _context = context;
      _passwordHasher = passwordHasher;
      _configuration = configuration;
      _httpClient = httpClient;
      _emailQueue = emailQueue;
      _activityLogger = activityLogger;
    }


    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto requestDto)
    {
      try
      {
        if (string.IsNullOrWhiteSpace(requestDto.Email))
        {
          throw new InvalidOperationException("A valid email is required");

        }

        var response = await _httpClient.PostAsJsonAsync("auth/login", requestDto);

        if (!response.IsSuccessStatusCode)
        {
          throw new InvalidOperationException("Invalid email or password");
        }

        var authResponse = await response.Content.ReadFromJsonAsync<AuthResponseDto>();

        if (authResponse == null)
        {
          throw new InvalidOperationException("Unable to process login response.");
        }

        return authResponse;

      }
      catch (Exception ex)
      {
        Console.WriteLine($"LoginAsync failed: {ex}");
        throw;
      }
    }

    public async Task<SignUpResponseDto> RegisterAsync(SignUpRequestDto request)
    {

      bool emailExist = await _context.Users
        .AnyAsync(u => u.Email == request.Email);


      if (emailExist)
      {
        throw new InvalidOperationException("This email is already registered");
      }

      if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains("@"))
      {
        throw new InvalidOperationException("A valid email address is required");
      }

      var userRole = await _context.Roles
        .FirstOrDefaultAsync(r => r.RoleName == "Student");

      if (userRole == null)
      {
        throw new InvalidOperationException("The default user role was not found.");
      }

      var school = await _context.Schools
        .FirstOrDefaultAsync(candidate => candidate.Name == request.SchoolName && candidate.IsActive);

      if (school == null)
      {
        throw new InvalidOperationException("Select a school from the published list.");
      }

      var user = SignUpMapper.ToUserModel(request);
      user.SchoolId = school.Id;

      user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

      user.RoleName = userRole.RoleName;
      user.Role = userRole;

      _context.Users.Add(user);
      await _context.SaveChangesAsync();

      await _activityLogger.LogAsync(
        AdminActivityLogModel.Registration,
        "Student registered",
        $"{user.FirstName} {user.LastName} registered from {school.Name}.",
        "User", user.Id.ToString(),
        actorName: $"{user.FirstName} {user.LastName}",
        actorRole: "Student");

      return new SignUpResponseDto
      {
        Message = "Registration successful. Continue to email verification."
      };
    }

    public async Task<bool> SendVerificationCodeAsync(string email)
    {
      if (string.IsNullOrWhiteSpace(email) || !email.Contains("@"))
      {
        throw new InvalidOperationException("A valid email address is required.");
      }

      var user = await _context.Users
        .FirstOrDefaultAsync(u => u.Email == email);

      if (user == null || user.EmailVerified)
      {
        throw new InvalidOperationException("The account cannot be verified.");
      }

      var now = DateTime.UtcNow;

      await _context.EmailVerifications
        .Where(v => v.UserId == user.Id && !v.IsUsed && v.ExpiresAtUtc <= now)
        .ExecuteUpdateAsync(update => update
          .SetProperty(v => v.IsUsed, true));

      var activeVerification = await _context.EmailVerifications
        .Where(v => v.UserId == user.Id && !v.IsUsed && v.ExpiresAtUtc > now)
        .FirstOrDefaultAsync();

      if (activeVerification != null)
      {
        return false;
      }

      string otp = RandomNumberGenerator
         .GetInt32(0, 1_000_000)
         .ToString("D6");

      var secretKey = _configuration["Otp:HashKey"]
    ?? throw new InvalidOperationException(
        "Otp:HashKey is missing from configuration.");

      string otpHash = Convert.ToHexString(
          HMACSHA256.HashData(
              Encoding.UTF8.GetBytes(secretKey),
              Encoding.UTF8.GetBytes(otp)));


      var verification = new EmailVerificationModel
      {
        UserId = user.Id,
        OtpHash = otpHash,
        ExpiresAtUtc = now.AddMinutes(10),
        CreatedAtUtc = now,
        IsUsed = false,
        Attempts = 0
      };

      _context.EmailVerifications.Add(verification);
      try
      {
        await _context.SaveChangesAsync();
      }
      catch (DbUpdateException ex) when (
        ex.InnerException is Npgsql.PostgresException
        {
          SqlState: Npgsql.PostgresErrorCodes.UniqueViolation,
          ConstraintName: "IX_email_verifications_user_id_unused"
        })
      {
        _context.Entry(verification).State = EntityState.Detached;
        return false;
      }

      try
      {
        _emailQueue.QueueEmail(
          email,
          "Your MunPath verification code",
          $"Your verification code is {otp}. It expires in 10 minutes.");
      }
      catch
      {
        verification.IsUsed = true;
        await _context.SaveChangesAsync();
        throw;
      }

      return true;
    }

    public async Task<bool> VerifyEmailAsync(VerifyEmailRequestDto request)
    {

      try
      {

        if (string.IsNullOrWhiteSpace(request.Otp) || request.Otp.Length != 6 || !request.Otp.All(char.IsDigit))
        {
          return false;
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == request.Email);

        if (user == null || user.EmailVerified)
        {
          return false;
        }

        //find the latest unused otp
        var verification = await _context.EmailVerifications
            .Where(v => v.UserId == user.Id && !v.IsUsed)
            .OrderByDescending(v => v.CreatedAtUtc)
            .FirstOrDefaultAsync();


        if (verification == null)
        {
          return false;
        }

        if (verification.ExpiresAtUtc <= DateTime.UtcNow)
        {
          verification.IsUsed = true;
          await _context.SaveChangesAsync();
          return false;
        }

        if (verification.Attempts >= 5)
        {
          verification.IsUsed = true;
          await _context.SaveChangesAsync();
          return false;
        }

        // 6. Generate the submitted OTP's hash
        var hashKey = _configuration["Otp:HashKey"]
            ?? throw new InvalidOperationException(
                "Otp:HashKey is missing from configuration.");

        string submittedHash = Convert.ToHexString(
            HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(hashKey),
                Encoding.UTF8.GetBytes(request.Otp)));

        // 7. Compare hashes safely
        bool isValid = CryptographicOperations.FixedTimeEquals(
            Convert.FromHexString(verification.OtpHash),
            Convert.FromHexString(submittedHash));

        if (!isValid)
        {
          verification.Attempts++;

          if (verification.Attempts >= 5)
          {
            verification.IsUsed = true;
          }

          await _context.SaveChangesAsync();
          return false;

        }


        // 8. Mark the OTP as used and verify the user's email

        verification.IsUsed = true;

        user.EmailVerified = true;



        await _context.SaveChangesAsync();
        return true;

      }
      catch (Exception ex)
      {
        Console.WriteLine($"VerifyEmailAsync failed: {ex}");
        throw;
      }

    }

    public async Task<bool> ForgotPasswordAsync(ForgotPasswordRequestDto request, string resetUrl)
    {
      if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains("@"))
      {
        throw new InvalidOperationException("A valid email address is required.");
      }

      var user = await _context.Users
        .FirstOrDefaultAsync(u => u.Email == request.Email);

      if (user == null)
      {
        return false;
      }

      var now = DateTime.UtcNow;

      var existingToken = await _context.MunPathTokens
        .Where(t => t.UserId == user.Id && !t.IsUsed && t.Expiration > now)
        .OrderByDescending(t => t.Expiration)
        .FirstOrDefaultAsync();

      if (existingToken != null)
      {
        return false;
      }

      string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
      string tokenHash = Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(token)));

      var munPathToken = new MunPathToken(tokenHash, now.AddHours(1), user.Id);

      _context.MunPathTokens.Add(munPathToken);
      await _context.SaveChangesAsync();

      var resetLink = QueryHelpers.AddQueryString(resetUrl, "token", token);
      _emailQueue.QueueEmail(
        request.Email,
        "MunPath Password Reset",
        $"Open this link to choose a new password for your MunPath account:\n\n{resetLink}\n\n" +
        $"If the link does not open, enter this reset token on the reset page: {token}\n" +
        "The link and token expire in 1 hour.");

      return true;
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordRequestDto request)
    {
      if (string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.NewPassword) || string.IsNullOrWhiteSpace(request.ConfirmPassword))
      {
        throw new InvalidOperationException("Token and passwords are required.");
      }

      if (request.NewPassword != request.ConfirmPassword)
      {
        throw new InvalidOperationException("Passwords do not match.");
      }

      var tokenHash = Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(request.Token)));

      await using var transaction = await _context.Database.BeginTransactionAsync();

      var userId = await _context.MunPathTokens
        .Where(t => t.TokenHash == tokenHash)
        .Select(t => (int?)t.UserId)
        .SingleOrDefaultAsync();

      if (userId is null)
      {
        return false;
      }

      var consumed = await _context.MunPathTokens
        .Where(t =>
          t.TokenHash == tokenHash &&
          !t.IsUsed &&
          t.Expiration > DateTimeOffset.UtcNow)
        .ExecuteUpdateAsync(update => update
          .SetProperty(t => t.IsUsed, true));

      if (consumed != 1)
      {
        return false;
      }

      var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId.Value);

      if (user == null)
      {
        return false;
      }

      user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);

      await _context.SaveChangesAsync();
      await transaction.CommitAsync();

      return true;
    }
  }
}
