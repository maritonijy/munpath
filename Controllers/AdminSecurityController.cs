using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.Models.Security;

namespace MunPath.Controllers;

[Authorize(Roles = "Admin")]
public sealed class AdminSecurityController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public AdminSecurityController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewData["ActiveDashboardNav"] = "security-counters";
        var counters = await _dbContext.SecurityAttackCounters
            .AsNoTracking()
            .OrderByDescending(counter => counter.EventCount)
            .ThenBy(counter => counter.AttackCategory)
            .ThenBy(counter => counter.AttackType)
            .ToListAsync();

        return View(new SecurityCountersPageViewModel(counters.Sum(counter => counter.EventCount), counters));
    }
}
