using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MunPath.Data;
using MunPath.DTOs.Auth;
using Microsoft.AspNetCore.Identity;
using MunPath.Models.User;
using MunPath.Services.Security;

namespace MunPathProject.Controllers
{
    [Route("[controller]")]
    public class LoginController : Controller
    {
        private readonly ILogger<LoginController> _logger;

        private readonly ApplicationDbContext DbContext;

        private readonly PasswordHasher<UserModel> _passwordHasher;
        private readonly IConfiguration _configuration;
        private readonly SecurityAttackCounterService _attackCounter;

        public LoginController(
            ILogger<LoginController> logger,
            ApplicationDbContext dbContext,
            IConfiguration configuration,
            SecurityAttackCounterService attackCounter)
        {
            _logger = logger;
            DbContext = dbContext;
            _passwordHasher = new PasswordHasher<UserModel>();
            _configuration = configuration;
            _attackCounter = attackCounter;
        }

        [HttpGet("")]
        [HttpGet("Index")]
        public IActionResult Index(bool externalLoginFailed = false)
        {
            // If user is already authenticated, continue to the questionnaire.
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Dashboard");
            }

            SetExternalProviderAvailability();
            ViewBag.ExternalLoginFailed = externalLoginFailed;

            return View(new LoginRequestDto());
        }

        [HttpPost("ExternalLogin")]
        [ValidateAntiForgeryToken]
        public IActionResult ExternalLogin(
            string provider,
            string? returnUrl = null,
            bool isSignUp = false,
            bool acceptPrivacyPolicy = false)
        {
            if (provider is not ("Google" or "Facebook"))
            {
                return BadRequest();
            }

            if (isSignUp && !acceptPrivacyPolicy)
            {
                TempData["ExternalLoginError"] = "Please acknowledge the Privacy Policy before creating an account.";
                return RedirectToAction("Index", "SignUp");
            }

            var isConfigured = provider == "Google"
                ? !string.IsNullOrWhiteSpace(_configuration["Authentication:Google:ClientId"]) &&
                  !string.IsNullOrWhiteSpace(_configuration["Authentication:Google:ClientSecret"])
                : !string.IsNullOrWhiteSpace(_configuration["Authentication:Facebook:AppId"]) &&
                  !string.IsNullOrWhiteSpace(_configuration["Authentication:Facebook:AppSecret"]);

            if (!isConfigured)
            {
                TempData["ExternalLoginError"] = $"{provider} sign-in is not configured yet.";
                return isSignUp
                    ? RedirectToAction("Index", "SignUp")
                    : RedirectToAction(nameof(Index));
            }

            var callbackUrl = Url.Action(
                nameof(ExternalLoginCallback),
                "Login",
                new
                {
                    provider,
                    returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null
                },
                Request.Scheme);

            return Challenge(
                new AuthenticationProperties
                {
                    RedirectUri = callbackUrl
                },
                provider);
        }

        [HttpGet("ExternalLoginCallback")]
        public async Task<IActionResult> ExternalLoginCallback(
            string provider,
            string? returnUrl = null)
        {
            if (provider is not ("Google" or "Facebook"))
            {
                return BadRequest();
            }

            var externalResult = await HttpContext.AuthenticateAsync("MunPath.External");
            if (!externalResult.Succeeded || externalResult.Principal == null)
            {
                await HttpContext.SignOutAsync("MunPath.External");
                TempData["ExternalLoginError"] = "Google or Facebook sign-in did not complete. Please try again.";
                return RedirectToAction(nameof(Index));
            }

            var identity = externalResult.Principal;
            var providerKey = identity.FindFirstValue(ClaimTypes.NameIdentifier);
            var emailClaim = identity.FindFirstValue(ClaimTypes.Email)
                ?? identity.FindFirstValue("email");
            var email = emailClaim?.Trim().ToLowerInvariant();
            var googleEmailVerified = string.Equals(
                identity.FindFirstValue("email_verified")
                    ?? identity.FindFirstValue("verified_email"),
                "true",
                StringComparison.OrdinalIgnoreCase);

            if (string.IsNullOrWhiteSpace(providerKey) ||
                string.IsNullOrWhiteSpace(email) ||
                email.Length > 254 ||
                (provider == "Google" && !googleEmailVerified))
            {
                await HttpContext.SignOutAsync("MunPath.External");
                if (string.IsNullOrWhiteSpace(email))
                {
                    _logger.LogWarning(
                        "External login provider {Provider} did not return an email claim. Available claim types: {ClaimTypes}",
                        provider,
                        string.Join(", ", identity.Claims.Select(claim => claim.Type)));
                    TempData["ExternalLoginError"] = "Google did not return your email address. Revoke MunPath's access in your Google Account connections, then try again and allow email access.";
                }
                else if (provider == "Google" && !googleEmailVerified)
                {
                    _logger.LogWarning(
                        "Google account email verification claim was missing or false. Available claim types: {ClaimTypes}",
                        string.Join(", ", identity.Claims.Select(claim => claim.Type)));
                    TempData["ExternalLoginError"] = "Google did not confirm that this email address is verified. Verify the email on your Google Account, then try again.";
                }
                else
                {
                    TempData["ExternalLoginError"] = "The email address returned by the provider is not valid for a MunPath account.";
                }
                return RedirectToAction(nameof(Index));
            }

            var externalLogin = await DbContext.ExternalLogins
                .Include(login => login.User)
                .FirstOrDefaultAsync(login =>
                    login.Provider == provider && login.ProviderKey == providerKey);

            UserModel user;
            if (externalLogin != null)
            {
                user = externalLogin.User;
            }
            else
            {
                var existingUser = await DbContext.Users
                    .Include(existingUser => existingUser.Role)
                    .FirstOrDefaultAsync(existingUser => existingUser.Email.ToLower() == email);

                if (existingUser == null)
                {
                    var studentRole = await DbContext.Roles
                        .FirstOrDefaultAsync(role => role.RoleName == "Student");

                    if (studentRole == null)
                    {
                        await HttpContext.SignOutAsync("MunPath.External");
                        _logger.LogError("Cannot create an OAuth user because the Student role is missing.");
                        TempData["ExternalLoginError"] = "Sign-in is temporarily unavailable. Please try again later.";
                        return RedirectToAction(nameof(Index));
                    }

                    var (firstName, lastName) = GetNames(identity);
                    user = new UserModel
                    {
                        FirstName = firstName,
                        LastName = lastName,
                        Email = email,
                        EmailVerified = true,
                        RoleName = studentRole.RoleName,
                        Role = studentRole
                    };
                    var randomPassword = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
                    user.PasswordHash = _passwordHasher.HashPassword(user, randomPassword);
                    DbContext.Users.Add(user);
                }
                else
                {
                    user = existingUser;
                    user.EmailVerified = true;
                }

                DbContext.ExternalLogins.Add(new ExternalLoginModel
                {
                    Provider = provider!,
                    ProviderKey = providerKey,
                    User = user
                });

                try
                {
                    await DbContext.SaveChangesAsync();
                }
                catch (DbUpdateException ex) when (
                    ex.InnerException is Npgsql.PostgresException
                    {
                        SqlState: Npgsql.PostgresErrorCodes.UniqueViolation
                    })
                {
                    _logger.LogWarning(ex, "Could not save external login for provider {Provider}.", provider);
                    await HttpContext.SignOutAsync("MunPath.External");
                    TempData["ExternalLoginError"] = "This provider account may already be linked. Please log in with your existing method.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException ex)
                {
                    _logger.LogError(ex, "Failed to save the external login for provider {Provider}.", provider);
                    await HttpContext.SignOutAsync("MunPath.External");
                    TempData["ExternalLoginError"] = "Sign-in is temporarily unavailable. Please try again later.";
                    return RedirectToAction(nameof(Index));
                }
            }

            await HttpContext.SignOutAsync("MunPath.External");
            if (!await SignInUserAsync(user))
            {
                TempData["ExternalLoginError"] = "This account has been deactivated. Contact an administrator.";
                return RedirectToAction(nameof(Index));
            }

            if (provider == "Google" && user.RoleName == "Student" && user.SchoolId is null)
            {
                return RedirectToAction(nameof(CompleteGoogleProfile));
            }

            return RedirectToAction("Index", "Dashboard");
        }

        [Authorize]
        [HttpGet("CompleteGoogleProfile")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> CompleteGoogleProfile()
        {
            if (await FindGoogleStudentWithoutSchoolAsync() is null)
            {
                return RedirectToAction("Index", "Dashboard");
            }

            await PopulateGoogleSchoolOptionsAsync();
            return View(new GoogleSchoolSelectionDto());
        }

        [Authorize]
        [HttpPost("CompleteGoogleProfile")]
        [ValidateAntiForgeryToken]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> CompleteGoogleProfile(GoogleSchoolSelectionDto model)
        {
            var user = await FindGoogleStudentWithoutSchoolAsync();
            if (user is null)
            {
                return RedirectToAction("Index", "Dashboard");
            }

            if (!ModelState.IsValid)
            {
                await PopulateGoogleSchoolOptionsAsync();
                return View(model);
            }

            var school = await DbContext.Schools
                .SingleOrDefaultAsync(candidate =>
                    candidate.Id == model.SchoolId && candidate.IsActive);
            if (school is null)
            {
                ModelState.AddModelError(
                    nameof(model.SchoolId),
                    "Select an active senior high school from the list.");
                await PopulateGoogleSchoolOptionsAsync();
                return View(model);
            }

            user.SchoolId = school.Id;
            await DbContext.SaveChangesAsync();
            return RedirectToAction("Index", "Dashboard");
        }

        [HttpPost("/Login/Index")]
        [EnableRateLimiting("auth-sensitive")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginRequestDto model)
        {
            if (!ModelState.IsValid)
            {
                SetExternalProviderAvailability();
                return View("Index", model);
            }

            var user = await DbContext.Users
                .FirstOrDefaultAsync(u => u.Email == model.Email);

            if (user == null)
            {
                await _attackCounter.RecordAsync("Authentication", "Failed login");
                ModelState.AddModelError("", "Invalid email or password.");
                SetExternalProviderAvailability();
                return View("Index", model);
            }

            // TODO: Verify password here
            var passwordResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            model.Password);

        if (passwordResult == PasswordVerificationResult.Failed)
        {
            await _attackCounter.RecordAsync("Authentication", "Failed login");
            ModelState.AddModelError("", "Invalid email or password.");
            SetExternalProviderAvailability();
            return View("Index", model);
        }

        if (!user.EmailVerified)
        {
            ModelState.AddModelError("", "Please verify your email before logging in.");
            SetExternalProviderAvailability();
            return View("Index", model);
        }

            if (!await SignInUserAsync(user, model.RememberMe))
            {
                ModelState.AddModelError("", "This account has been deactivated. Contact an administrator.");
                SetExternalProviderAvailability();
                return View("Index", model);
            }

            return RedirectToAction("Index", "Dashboard");
        }

        private void SetExternalProviderAvailability()
        {
            ViewBag.GoogleEnabled =
                !string.IsNullOrWhiteSpace(_configuration["Authentication:Google:ClientId"]) &&
                !string.IsNullOrWhiteSpace(_configuration["Authentication:Google:ClientSecret"]);
            ViewBag.FacebookEnabled =
                !string.IsNullOrWhiteSpace(_configuration["Authentication:Facebook:AppId"]) &&
                !string.IsNullOrWhiteSpace(_configuration["Authentication:Facebook:AppSecret"]);
        }

        private async Task<UserModel?> FindGoogleStudentWithoutSchoolAsync()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            {
                return null;
            }

            var user = await DbContext.Users.SingleOrDefaultAsync(candidate =>
                candidate.Id == userId &&
                candidate.RoleName == "Student" &&
                candidate.SchoolId == null);
            if (user is null)
            {
                return null;
            }

            var hasGoogleLogin = await DbContext.ExternalLogins.AnyAsync(login =>
                login.UserId == userId && login.Provider == "Google");
            return hasGoogleLogin ? user : null;
        }

        private async Task PopulateGoogleSchoolOptionsAsync()
        {
            ViewBag.SchoolOptions = await DbContext.Schools
                .AsNoTracking()
                .Where(school => school.IsActive)
                .OrderBy(school => school.Name)
                .ToListAsync();
        }

        private async Task<bool> SignInUserAsync(UserModel user, bool rememberMe = false)
        {
            if (!user.IsActive)
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignOutAsync("MunPath.External");
                return false;
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.RoleName)
            };

            var claimsIdentity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            // "Remember me" keeps the cookie after the browser closes for 14 days;
            // otherwise it is a session cookie that still expires after the inactivity timeout.
            var properties = new AuthenticationProperties();
            if (rememberMe)
            {
                properties.IsPersistent = true;
                properties.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(14);
            }

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                properties);

            return true;
        }

        private static (string FirstName, string LastName) GetNames(ClaimsPrincipal identity)
        {
            var firstName = identity.FindFirstValue(ClaimTypes.GivenName);
            var lastName = identity.FindFirstValue(ClaimTypes.Surname);
            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            {
                var fullName = identity.FindFirstValue(ClaimTypes.Name) ?? "MunPath Student";
                var nameParts = fullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                if (string.IsNullOrWhiteSpace(firstName))
                {
                    firstName = nameParts.FirstOrDefault() ?? "MunPath";
                }
                if (string.IsNullOrWhiteSpace(lastName))
                {
                    lastName = nameParts.Length > 1 ? nameParts[1] : "Student";
                }
            }

            return (firstName[..Math.Min(firstName.Length, 50)], lastName[..Math.Min(lastName.Length, 50)]);
        }

        [HttpPost("/Logout")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            // Deletes the authentication cookie
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Login");
        }

        [HttpGet("/AccessDenied")]
        public IActionResult AccessDenied()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            ViewData["StatusCode"] = StatusCodes.Status403Forbidden;
            ViewData["StatusTitle"] = "This page is off your path";
            ViewData["StatusMessage"] = "You don’t have permission to access this page.";
            return View("~/Views/Home/StatusCode.cshtml");
        }



        

       
    }
}
