using Microsoft.EntityFrameworkCore;
using MunPath.Services.Auth;
using MunPath.Data;
using Microsoft.AspNetCore.Identity;
using MunPath.Models.User;
using MunPath.Services.Email;
using MunPath.Services.Security;
using MunPath.Services.Preferences;
using MunPath.Filters;
using MunPath.Middleware;
using System.Threading.RateLimiting;



namespace MunPath.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection ApplicationService(this IServiceCollection services, IConfiguration configuration)
        {
             services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

             services.AddScoped<AuthService>();
             services.AddScoped<PasswordHasher<UserModel>>();
             services.AddScoped<UserPreferenceService>();
             services.AddScoped<UserPreferenceFilter>();
             services.AddSingleton<EmailQueueService>();
             services.AddSingleton<IEmailQueue>(serviceProvider =>
                 serviceProvider.GetRequiredService<EmailQueueService>());
             services.AddSingleton<IEmailSender, SmtpEmailSender>();
             services.AddHostedService<EmailBackgroundService>();
             services.AddSingleton<MunPath.Services.Recommendation.RecommendationService>();
             services.AddSingleton<SecurityAttackCounterService>();
             services.AddScoped<AttackSignalDetectionMiddleware>();
             services.AddHostedService<SecurityAttackCounterFlushService>();

            return services;
        }

        public static IServiceCollection AddGlobalRateLimiting(
        this IServiceCollection services,
        IWebHostEnvironment environment)
    {
        services.AddRateLimiter(options =>
        {
            options.GlobalLimiter =
                PartitionedRateLimiter.Create<HttpContext, string>(
                    context =>
                        context.Request.Path.Equals("/Home/StatusCode", StringComparison.OrdinalIgnoreCase)
                            ? RateLimitPartition.GetNoLimiter<string>("status-page")
                            : RateLimitPartition.GetFixedWindowLimiter(
                                context.Connection.RemoteIpAddress?.ToString()
                                    ?? "unknown",
                                _ => new FixedWindowRateLimiterOptions
                                {
                                    PermitLimit = 100,
                                    Window = TimeSpan.FromMinutes(1),
                                    AutoReplenishment = true,
                                    QueueLimit = 0
                                }));

            options.RejectionStatusCode =
                StatusCodes.Status429TooManyRequests;

            options.AddPolicy("auth-sensitive", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(5),
                        AutoReplenishment = true,
                        QueueLimit = 0
                    }));

            options.OnRejected = async (context, cancellationToken) =>
            {
                var attackCounter = context.HttpContext.RequestServices.GetRequiredService<SecurityAttackCounterService>();
                await attackCounter.RecordAsync("Availability", "Rate limit rejection", cancellationToken);

                var response = context.HttpContext.Response;
                response.StatusCode = StatusCodes.Status429TooManyRequests;
                response.Headers.CacheControl = "no-store";
            };
        });

        return services;
    }
    }
}
