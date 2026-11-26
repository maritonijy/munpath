using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;
using MunPath.DTOs.Auth;
using MunPath.Services.Auth;
using MunPath.Data;
using Microsoft.EntityFrameworkCore;

namespace MunPath.Controllers
{
    [Route("[controller]")]
    public class SignUpController : Controller
    {
        private readonly ILogger<SignUpController> _logger; 
        private readonly AuthService _authService;
        private readonly ApplicationDbContext _dbContext;


        public SignUpController(
            ILogger<SignUpController> logger,
            AuthService authService,
            ApplicationDbContext dbContext)
        {
            _logger = logger;
            _authService = authService;
            _dbContext = dbContext;
        }
        
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            await PopulateSchoolOptionsAsync();
            return View();
        }

        [HttpPost]
        [EnableRateLimiting("auth-sensitive")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(SignUpRequestDto signup)
        {
            if(!ModelState.IsValid)
            {
                await PopulateSchoolOptionsAsync();
                return View(signup);
            }

            try
            {
               await _authService.RegisterAsync(signup);

               TempData["SuccessMessage"] = "Account created! Please verify your email";

               return RedirectToAction("Index", "VerifyEmail", new { email = signup.Email });

            }
            catch(InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                await PopulateSchoolOptionsAsync();
                return View(signup);

            }
            
        }

        private async Task PopulateSchoolOptionsAsync()
        {
            ViewBag.SchoolOptions = await _dbContext.Schools
                .AsNoTracking()
                .Where(school => school.IsActive)
                .OrderBy(school => school.Name)
                .Select(school => school.Name)
                .ToListAsync();
        }

    }
}
