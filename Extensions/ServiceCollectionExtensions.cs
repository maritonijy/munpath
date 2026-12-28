using Microsoft.EntityFrameworkCore;
using MunPath.Services.Auth;
using MunPath.Data;
using Microsoft.AspNetCore.Identity;
using MunPath.Models.User;
using MunPath.Services.Email;
using MunPath.Services.Security;
using MunPath.Services.Recommendation;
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
             services.AddHttpContextAccessor();
             services.AddScoped<MunPath.Services.Admin.AdminActivityLogger>();
             services.AddScoped<MunPath.Services.Admin.AdminAnalyticsService>();
             services.AddScoped<MunPath.Services.Admin.AdminReportService>();
             services.AddScoped<MunPath.Services.Admin.AdminRecordsService>();
             services.AddSingleton<PasswordHasher<UserModel>>();
             services.AddSingleton<EmailQueueService>();
             services.AddSingleton<IEmailQueue>(serviceProvider => serviceProvider.GetRequiredService<EmailQueueService>());
             services.AddSingleton<IEmailSender, SmtpEmailSender>();
             services.AddHostedService<EmailBackgroundService>();
             services.AddSingleton<RecommendationService>();
             services.AddSingleton<SecurityAttackCounterService>();
             services.AddScoped<AttackSignalDetectionMiddleware>();
             services.AddHostedService<SecurityAttackCounterFlushService>();

            return services;
        }

        // Stylesheets, scripts, fonts and images must keep loading even when a
        // visitor is throttled, otherwise the error page itself comes back unstyled.
        private static bool IsStaticAssetRequest(HttpContext context)
        {
            var path = context.Request.Path;

            if (Path.HasExtension(path.Value))
            {
                return true;
            }

            return path.StartsWithSegments("/css")
                || path.StartsWithSegments("/js")
                || path.StartsWithSegments("/lib")
                || path.StartsWithSegments("/Images")
                || path.StartsWithSegments("/_framework")
                || path.StartsWithSegments("/_content");
        }

        public static IServiceCollection AddGlobalRateLimiting(
        this IServiceCollection services,
        IWebHostEnvironment environment)
        {
            services.AddRateLimiter(options =>
            {
                options.GlobalLimiter =
                    PartitionedRateLimiter.Create<HttpContext, string>(
                        context => context.Request.Path.Equals("/Home/StatusCode", StringComparison.OrdinalIgnoreCase)
                            ? RateLimitPartition.GetNoLimiter<string>("status-page")
                            : IsStaticAssetRequest(context)
                                ? RateLimitPartition.GetNoLimiter<string>("static-asset")
                            : RateLimitPartition.GetFixedWindowLimiter(
                                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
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
                    var userId = int.TryParse(
                        context.HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                        out var parsedUserId)
                        ? parsedUserId
                        : (int?)null;
                    var feature = context.HttpContext.GetEndpoint()?.DisplayName;
                    await attackCounter.RecordAsync(
                        "Availability",
                        "Rate limit rejection",
                        cancellationToken,
                        userId,
                        string.IsNullOrWhiteSpace(feature)
                            ? "Request pipeline"
                            : feature[..Math.Min(feature.Length, 160)],
                        "Rejected");

                    var response = context.HttpContext.Response;
                    response.StatusCode = StatusCodes.Status429TooManyRequests;
                    response.Headers.CacheControl = "no-store";

                    // Tell clients how long the limiter expects them to wait.
                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        var seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
                        response.Headers.RetryAfter = seconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    }
                };
            });

            return services;
        }
    }
}
