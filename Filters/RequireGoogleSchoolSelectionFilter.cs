using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;

namespace MunPath.Filters;

public sealed class RequireGoogleSchoolSelectionFilter : IAsyncActionFilter
{
    private static readonly HashSet<string> StudentDashboardControllers = new(StringComparer.OrdinalIgnoreCase)
    {
        "Dashboard",
        "Recommendation",
        "AssessmentHistory",
        "Evaluation"
    };

    private readonly ApplicationDbContext _dbContext;

    public RequireGoogleSchoolSelectionFilter(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var controllerName = context.RouteData.Values["controller"]?.ToString();
        var principal = context.HttpContext.User;
        if (controllerName is null ||
            !StudentDashboardControllers.Contains(controllerName) ||
            principal.Identity?.IsAuthenticated != true ||
            !principal.IsInRole("Student") ||
            !int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            await next();
            return;
        }

        var schoolIsMissing = await _dbContext.ExternalLogins.AnyAsync(login =>
            login.UserId == userId &&
            login.Provider == "Google" &&
            login.User.SchoolId == null,
            context.HttpContext.RequestAborted);

        if (schoolIsMissing)
        {
            context.Result = new RedirectToActionResult(
                "CompleteGoogleProfile",
                "Login",
                routeValues: null);
            return;
        }

        await next();
    }
}
