using System.Security.Claims;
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

        return View(matches);
    }
}
