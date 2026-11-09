using Microsoft.EntityFrameworkCore;
using MunPath.Services.Auth;
using MunPath.Data;
using Microsoft.AspNetCore.Identity;
using MunPath.Models.User;
using MunPath.Services.Email;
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
             services.AddSingleton<EmailQueueService>();
             services.AddSingleton<IEmailQueue>(serviceProvider =>
                 serviceProvider.GetRequiredService<EmailQueueService>());
             services.AddSingleton<IEmailSender, SmtpEmailSender>();
             services.AddHostedService<EmailBackgroundService>();
             services.AddSingleton<MunPath.Services.Recommendation.RecommendationService>();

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
                        RateLimitPartition.GetFixedWindowLimiter(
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
            options.OnRejected = async (context, cancellationToken) =>
            {
                var response = context.HttpContext.Response;
                response.StatusCode = StatusCodes.Status429TooManyRequests;
                response.ContentType = "text/html; charset=utf-8";
                response.Headers.CacheControl = "no-store";

                var errorPagePath = Path.Combine(environment.WebRootPath, "429.html");
                var page = await File.ReadAllTextAsync(errorPagePath, cancellationToken);
                await response.WriteAsync(page, cancellationToken);
            };
        });

        return services;
    }
    }
}
