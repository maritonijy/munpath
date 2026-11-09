# MunPath Project Context

This document is a source-grounded handoff for an AI assistant or developer joining the repository. Treat repository code as authoritative when it differs from this document. Do not inspect, request, repeat, or store secret values. Configuration is described by key name only.

## Project identity and purpose

- **Project name:** MunPath (explicit in the repository name references, README, and UI).
- **What it does:** An ASP.NET Core MVC web application for student accounts and college-pathway exploration.
- **Intended users:** Student-facing, likely high-school/SHS students (inferred from the UI and the bundled student-program dataset).
- **Product status:** Account and authentication features are implemented. The user confirms academic guidance is in progress; the current code contains an academic-record entity but no evident recommendation or program-exploration workflow.

## Tech stack

Confirmed from project files:

- C# with ASP.NET Core MVC, targeting **.NET 9** (`net9.0`).
- EF Core with the Npgsql PostgreSQL provider.
- PostgreSQL is the intended relational database. README references Supabase; a documentation page references Neon, so actual hosting is unknown.
- Razor views for server-rendered pages; Bootstrap/Bootswatch, jQuery validation, and local CSS/JavaScript for presentation.
- Cookie authentication and claims-based identity for local sessions.
- ASP.NET Core Identity's `PasswordHasher<UserModel>` for password hashes. This is not the full ASP.NET Core Identity user/store system.
- Optional Google and Facebook OAuth handlers.
- MailKit/MimeKit for SMTP email, with a Channel-based in-process queue and hosted background worker.
- Data Annotations for form/model validation and handwritten static mapper methods.
- Built-in `ILogger<T>` logging. Some service code instead writes exception details to standard output.

Package references in `MunPath.csproj`:

| Package | Declared version | Observed role |
|---|---:|---|
| `Microsoft.AspNetCore.Authentication.Facebook` | 9.0.22 | Facebook OAuth handler |
| `Microsoft.AspNetCore.Authentication.Google` | 9.0.22 | Google OAuth handler |
| `MailKit` | 4.18.1 | SMTP email transport and MIME messages |
| `Microsoft.EntityFrameworkCore.Design` | 8.* | EF design-time/migrations tooling |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 8.* | PostgreSQL EF Core provider |

The application targets .NET 9 while the EF Design and Npgsql provider references use 8.*. The project currently builds, but confirm whether this version alignment is deliberate before upgrading or changing database tooling. No separate test project, test framework, AutoMapper, FluentValidation, or API framework was found.

## Architecture and request flow

This is one MVC web project, not a multi-project Clean Architecture solution. There is no separate repository layer.

Typical signup flow:

1. The signup Razor form posts `SignUpRequestDto` to `SignUpController`.
2. The controller checks `ModelState` and calls `AuthService.RegisterAsync`.
3. `AuthService` checks for a duplicate email, looks up the `Student` role, hashes the password, creates an unverified user, and saves through `ApplicationDbContext`.
4. The controller redirects to `/VerifyEmail?email=...`.
5. The verification page's JavaScript posts to `/VerifyEmail/SendCode`; `AuthService` creates and stores a hash of the OTP and queues the plaintext code for email delivery.
6. The in-memory email queue is consumed by `EmailBackgroundService`, which uses `IEmailSender`/`SmtpEmailSender`.
7. The verification form posts the email and OTP; a valid OTP marks both the verification record used and the user's email verified.

Local login flow:

1. The login form posts to `/Login/Index`.
2. `LoginController` loads a user from EF, verifies their password hash, and requires `EmailVerified`.
3. It creates claims and calls `SignInAsync`, which issues the authentication cookie.

External login flow:

1. `/Login/ExternalLogin` checks the provider name and configured credentials, then starts the provider challenge.
2. `/Login/ExternalLoginCallback` validates provider identity/email (and Google's verified-email claim), finds or creates/links a local account, then issues the local cookie.

Password reset flow:

1. `/PasswordReset` accepts an email and invokes `AuthService.ForgotPasswordAsync`.
2. The service stores a random token's SHA-256 hash and emails the raw token/link.
3. `/PasswordReset/Reset` accepts the token and new password. The service consumes a valid, unexpired token and updates the password hash in a transaction.

Other flow details:

- `LoginController` directly uses `ApplicationDbContext`; not every persistence operation is routed through `AuthService`.
- `AuthService.LoginAsync` uses `HttpClient` to post to `"auth/login"` and is not the method used by `LoginController`. No corresponding API endpoint or configured `HttpClient` base address was identified.
- DI, EF configuration, hosted email service, and global rate limiting are registered in `Extensions/ServiceCollectionExtensions.cs`.
- The request pipeline in `Program.cs` uses exception handling/HSTS outside Development, HTTPS redirection, routing, rate limiting, static files, authentication, authorization, then MVC route mapping.

## Repository structure

| Path | Purpose |
|---|---|
| `Program.cs` | App startup, `.env` loading, auth providers/cookies, middleware, and default MVC route |
| `MunPath.csproj` | Target framework and NuGet dependencies |
| `Controllers/` | MVC pages, forms, and auth callbacks |
| `Models/` | EF entities and supporting email job model |
| `DTOs/Auth/` | Signup, login, verification, password reset, and response DTOs |
| `Services/Authentication/` | Account/authentication business operations |
| `Services/Email/` | Email queue, background worker, SMTP sender, and sender interface |
| `Abstraction/` | Auth and email interfaces; some interfaces are not currently wired into consumers |
| `Data/` | EF `ApplicationDbContext` and relationship/index configuration |
| `Mappers/` | Handwritten signup and user DTO mapping |
| `Extensions/` | Service registration and global rate-limit setup |
| `Migrations/` | EF-generated PostgreSQL schema migrations and model snapshot |
| `Views/` | Razor views grouped by controller/page, plus shared layout |
| `wwwroot/` | CSS/JS and static assets; includes vendored Bootstrap/jQuery and `429.html` |
| `Documentation/` | Feature notes for signup, authentication, external login, and email OTP |
| `Properties/launchSettings.json` | Local HTTP/HTTPS launch profiles and Development environment |
| `.gitlab-ci.yml` | GitLab CI configuration; includes SAST template |
| `README.md` | Project overview and local setup notes |
| `SHS Survey (MunPath) - student_program_dataset.csv` | Bundled student/program dataset; contents not analyzed |

Namespace casing/naming is inconsistent in places (`MunPath`, `munpath`, and `MunPathProject`). `Models/EmailVerification/EmailJob.cs` and `Models/StudentAcademicRecords/StudentAcademicRecordModel.cs` use `MunPathProject` namespaces. Keep existing conventions in mind when working in a specific area and avoid expanding this inconsistency unnecessarily.

## Domain model and business rules

Entities and relationships configured in `Data/ApplicationDbContext.cs`:

- **`UserModel`** (`User` table): first name, last name, email, password hash, `EmailVerified`, and required role name/navigation. Email is unique. The signup path assigns the `Student` role.
- **`RoleModel`** (`Roles` table): role name is the key. Code expects a `Student` row but no role seeding was found.
- **`ExternalLoginModel`** (`external_logins`): provider name/key and user FK. Provider + provider key is unique; deleting the user cascades to external login records.
- **`EmailVerificationModel`** (`email_verifications`): user FK, OTP hash, expiry, attempt count, creation time, and used flag. There is a nonnegative attempts check and a filtered unique index that permits one unused verification per user.
- **`MunPathToken`** (`munpath_tokens`): user FK, unique token hash, expiry, and used flag; used for password resets.
- **`StudentAcademicRecord`** (`student_academic_record`): one-to-one user FK, optional strand and GWA; GWA has a 1.0–5.0 range annotation. No related controller/service flow was found.

Observed rules:

- Signup requires first/last name, valid email, password of at least eight characters, matching confirmation, and privacy-policy acknowledgement.
- Signup stores a hashed password and unverified account.
- Verification code is six digits, expires after ten minutes, and allows at most five attempts. A fixed-time hash comparison is used.
- Password reset tokens are random, stored as SHA-256 hashes, and expire after one hour. Reset consumes the token before changing the password inside a database transaction.
- Password login requires a verified email.
- Google OAuth requires Google's email-verified claim. OAuth users are created or linked by provider identity and email; this behavior should be reviewed carefully if modified.

The configured user-to-role FK uses cascade delete. Confirm that deleting a role should cascade to its users before changing this relationship or role lifecycle.

## API and routes

The app exposes MVC page/form routes, not a versioned REST API. No `/api/*` endpoints or API versioning were found.

| Route | Methods | Behavior |
|---|---|---|
| `/` | GET | Default route to `HomeController.Index` |
| `/Home/Privacy` | GET | Privacy page |
| `/SignUp` | GET, POST | Signup form and registration |
| `/Login` and `/Login/Index` | GET | Login page |
| `/Login/Index` | POST | Local email/password login |
| `/Login/ExternalLogin` | POST | Begin Google/Facebook OAuth |
| `/Login/ExternalLoginCallback` | GET | OAuth callback, account matching/creation, cookie sign-in |
| `/Logout` | POST | Sign out |
| `/AccessDenied` | GET | Access denied action |
| `/VerifyEmail` | GET, POST | Show OTP form and verify email |
| `/VerifyEmail/SendCode` | POST | Queue OTP; returns a JSON message |
| `/PasswordReset` | GET, POST | Request password-reset instructions |
| `/PasswordReset/Reset` | GET, POST | Display reset form and submit token/new password |

Antiforgery validation is applied to the primary form POST actions. No `[Authorize]` attributes were found in controllers, although authentication and authorization middleware are configured.

## Conventions and implementation notes

- Controllers are named `*Controller`; views are grouped by controller in `Views/`.
- Form types are DTOs with Data Annotation validation. Static mapper methods exist for signup and user response mapping.
- Actions generally return Razor views or redirects; OTP send returns a small JSON object.
- EF operations in `AuthService` are asynchronous. Login controller also performs async EF queries.
- Auth cookies are configured `HttpOnly`, HTTPS-only (`SecurePolicy.Always`), `SameSite=Lax`, 30-minute expiry, sliding expiration. An external cookie scheme has a five-minute expiry.
- Login claims include ID, full name, email, and role.
- Global fixed-window rate limiting is partitioned by remote IP: 100 requests per minute, no queue, and 429 HTML response from `wwwroot/429.html`.
- The email channel is unbounded, in-memory, and non-durable; the worker retries up to three times. Queued work is lost if the process exits.
- `Program.cs` loads `.env` from the current working directory before default configuration providers; existing environment variables take precedence.
- OAuth providers are registered only when the corresponding client ID/secret config keys are non-empty.
- `IAuthService` exists but DI registers concrete `AuthService` and controllers inject that concrete type. Email interfaces are partly wired to concrete singleton services.
- Some error paths log with `Console.WriteLine`, some use `ILogger`, and some exceptions propagate. Error handling is not fully uniform.

## Configuration and environments (names only)

Do not put values for these settings in this document:

- `ConnectionStrings:DefaultConnection`
- `Authentication:Google:ClientId`
- `Authentication:Google:ClientSecret`
- `Authentication:Facebook:AppId`
- `Authentication:Facebook:AppSecret`
- `Otp:HashKey`
- `EmailSettings:Host`
- `EmailSettings:Port`
- `EmailSettings:Email`
- `EmailSettings:AppPassword`
- `ASPNETCORE_ENVIRONMENT`

`.env` is ignored by Git. Local launch profiles set the environment to `Development`; local URLs are configured in `Properties/launchSettings.json`. Non-Development environments enable exception handling and HSTS. Configuration files were not inspected because they may contain secrets; actual deployed settings and providers remain unknown.

## Build, run, test, and deploy

- Local README workflow: `dotnet restore`, `dotnet build`, `dotnet run`.
- Verification performed for this context: `dotnet --version` reported 9.0.123; `dotnet build` succeeded with zero warnings and zero errors.
- No test project or test framework was found, so no automated tests were run.
- EF migrations are stored in `Migrations/`; README describes applying them with `dotnet ef database update`. Confirm target environment and migration state before running against a real database.
- GitLab CI currently includes GitLab SAST in a `test` stage; no build/test/deploy jobs were evident.
- README documents provider callback paths `/signin-google` and `/signin-facebook` and describes local user secrets/environment variables for OAuth configuration. Do not copy secret values into source or context documents.

## Current state, technical debt, and questions

Confirmed or observed:

- Account flows are the most developed part of the application.
- Academic program guidance is in progress per the project owner; the current repository evidence is an academic record model and a bundled dataset, not a working recommendation feature.
- README says the app is under development. The working tree was clean when inspected.
- No role seed/migration was found, despite signup/OAuth requiring a `Student` role.
- README refers to Supabase PostgreSQL while a documentation file refers to Neon; hosting is unknown.
- The project has no identified automated test suite.
- The authentication module has both cookie-based logic in `LoginController` and legacy/token-oriented DTOs and `AuthService.LoginAsync`. The latter posts to `"auth/login"` and appears unused by current login actions.
- Configured cookie redirect paths (`/Account/Login`, `/Account/AccessDenied`) do not match the visible login/access-denied routes (`/Login`, `/AccessDenied`). Logout also redirects to an Account route. Validate intended UX before changing routes.
- The `PasswordHasher` result may indicate rehash needed, but the current local login path only checks for `Failed`; verify whether rehashing should be handled.
- The names and namespaces are inconsistent, and some service/controller abstractions are not used consistently.
- The rate limiter and email worker are per-process; deployment topology, proxy/IP forwarding, and durability/scaling requirements are not known.

Open questions to resolve with the project owner:

1. Which PostgreSQL host/service is used in each environment?
2. How is the required `Student` role provisioned, and is the database already migrated?
3. What student inputs and product behavior are planned for academic guidance/recommendations?
4. Is `AuthService.LoginAsync` intended to call a separate service, or is it leftover code?
5. Are cookie redirects and logout redirects intentionally pointed at `/Account/*`, or should they use the visible `/Login` routes?
6. What is the intended deployment platform, CI build/test process, and email-queue reliability requirement?
7. Should any routes/pages beyond login be protected by authorization?

## Guidance for future AI assistants

- Treat this file as a concise orientation, not a substitute for reading relevant source files before making changes.
- Preserve the existing MVC + EF Core + Razor conventions and make changes in the relevant existing layers unless the project owner asks for an architectural change.
- Before coding, state which files are expected to change. Ask the owner before assuming unresolved business behavior, data lifecycle, deployment, or API requirements.
- Never ask for or reveal secret values. Refer to configuration by key name only; do not inspect or quote values from appsettings, `.env`, user secrets, key vaults, certificates, or deployment variables.
- Do not claim academic guidance or API capabilities exist until they are verified in code.
