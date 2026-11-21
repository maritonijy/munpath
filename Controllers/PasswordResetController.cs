using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using munpath.DTOs.Auth;
using MunPath.Services.Auth;

namespace MunPath.Controllers
{
    [Route("[controller]")]
    public class PasswordResetController : Controller
    {
        private readonly AuthService _authService;

        public PasswordResetController(AuthService authService)
        {
            _authService = authService;
        }

        [HttpGet("")]
        public IActionResult Index()
        {
            return View("~/Views/PasswordReset/Index.cshtml", new ForgotPasswordRequestDto());
        }

        [HttpPost("")]
        [EnableRateLimiting("auth-sensitive")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ForgotPasswordRequestDto request)
        {
            if (!ModelState.IsValid)
            {
                return View("~/Views/PasswordReset/Index.cshtml", request);
            }

            var resetUrl = Url.Action(
                nameof(Reset),
                "PasswordReset",
                values: null,
                protocol: Request.Scheme);
            if (resetUrl is null)
            {
                throw new InvalidOperationException("Unable to generate the password reset URL.");
            }

            await _authService.ForgotPasswordAsync(request, resetUrl);

            TempData["SuccessMessage"] =
                "If an account matches that email, password reset instructions will be sent. If you recently requested a reset, check your inbox.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet("Reset")]
        public IActionResult Reset([FromQuery] string? token)
        {
            return View(
                "~/Views/PasswordReset/Reset.cshtml",
                new ResetPasswordRequestDto { Token = token ?? string.Empty });
        }

        [HttpPost("Reset")]
        [EnableRateLimiting("auth-sensitive")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reset(ResetPasswordRequestDto request)
        {
            if (!ModelState.IsValid)
            {
                return View("~/Views/PasswordReset/Reset.cshtml", request);
            }

            var reset = await _authService.ResetPasswordAsync(request);
            if (!reset)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "That reset token is invalid, expired, or has already been used.");
                return View("~/Views/PasswordReset/Reset.cshtml", request);
            }

            TempData["SuccessMessage"] = "Your password has been reset. You can now log in.";
            return RedirectToAction("Index", "Login");
        }
    }
}
