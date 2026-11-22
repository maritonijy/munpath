using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MunPath.Models.User;
using MunPath.Services.Preferences;

namespace MunPath.Filters;

/// <summary>
/// Loads the signed-in student's appearance and notification preferences once per
/// request. Views receive the appearance values through ViewData so the theme and
/// font size are applied before the page is painted.
/// </summary>
public sealed class UserPreferenceFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var principal = context.HttpContext.User;
        if (principal.Identity?.IsAuthenticated == true &&
            int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            var service = context.HttpContext.RequestServices.GetRequiredService<UserPreferenceService>();
            var preferences = await service.GetAsync(userId, context.HttpContext.RequestAborted);
            context.HttpContext.Items[UserPreferenceService.HttpItemKey] = preferences;

            if (context.Controller is Controller controller)
            {
                controller.ViewData["AppearanceTheme"] = preferences.Theme;
                controller.ViewData["AppearanceFontSize"] = preferences.FontSize;
            }
        }

        await next();
    }
}
