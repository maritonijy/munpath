using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.Services.Recommendation;

namespace MunPath.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public DashboardController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdValue, out var userId))
        {
            return Forbid();
        }

        var matches = await _dbContext.StudentProgramMatches
            .Where(match => match.UserId == userId)
            .OrderByDescending(match => match.Score)
            .ThenBy(match => match.ProgramCode)
            .Select(match => new ProgramScore(match.ProgramCode, match.Score))
            .ToListAsync();

        var profileJson = await _dbContext.studentAcademicRecords
            .Where(record => record.UserId == userId)
            .Select(record => record.InterestProfile)
            .SingleOrDefaultAsync();
        ViewBag.InterestProfile = profileJson == null
            ? null
            : JsonSerializer.Deserialize<Dictionary<string, int>>(profileJson);

        return View(matches);
    }

    [HttpGet]
    public IActionResult Settings()
    {
        return View();
    }

    [HttpGet]
    public IActionResult ConfirmDeleteProfile()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProfile(bool confirmDeletion)
    {
        if (!confirmDeletion)
        {
            ViewBag.ConfirmationError = "Please confirm that you want to permanently delete your profile.";
            return View("ConfirmDeleteProfile");
        }

        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdValue, out var userId))
        {
            return Forbid();
        }

        var deletedCount = await _dbContext.Users
            .Where(user => user.Id == userId)
            .ExecuteDeleteAsync();

        if (deletedCount == 0)
        {
            return NotFound();
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }
}
