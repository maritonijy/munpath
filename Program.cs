
using System.Threading.RateLimiting;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Facebook;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.ResponseCompression;
using MunPath.Data;
using MunPath.Extensions;
using MunPath.Filters;
using MunPath.Services.Evaluation;
using MunPath.Middleware;
using MunPath.Services.Security;

if (args.Contains("--train"))
{
    MunPath.Services.Recommendation.ModelTrainer.Run(Directory.GetCurrentDirectory());
    return;
}

// Read local secrets before the default configuration providers load.
LoadDotEnv(Path.Combine(Directory.GetCurrentDirectory(), ".env"));

var builder = WebApplication.CreateBuilder(args);

// Add services.
builder.Services.AddScoped<RequireGoogleSchoolSelectionFilter>();
builder.Services.AddControllersWithViews(options =>
    options.Filters.AddService<RequireGoogleSchoolSelectionFilter>());
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
    [
        "text/javascript",
        "application/javascript",
        "image/svg+xml"
    ]).ToArray();
});
builder.Services.ApplicationService(builder.Configuration);
builder.Services.AddSingleton<EvaluationPdfService>();
builder.Services.AddSingleton<MunPath.Services.Assessment.AssessmentPdfService>();

// Register the database-dependent worker only outside Development.
if (!builder.Environment.IsDevelopment())
{
    builder.Services.AddHostedService<SecurityAttackCounterFlushService>();
}

// Configure Cookie Authentication.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login";
        options.AccessDeniedPath = "/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;

        options.Cookie.Name = "MunPath.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
    })
    .AddCookie("MunPath.External", options =>
    {
        options.Cookie.Name = "MunPath.External";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
    });

var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];

if (!string.IsNullOrWhiteSpace(googleClientId) &&
    !string.IsNullOrWhiteSpace(googleClientSecret))
{
    builder.Services.AddAuthentication()
        .AddGoogle("Google", options =>
        {
            options.ClientId = googleClientId;
            options.ClientSecret = googleClientSecret;
            options.SignInScheme = "MunPath.External";
            options.Scope.Add("email");
            options.Scope.Add("profile");
            options.ClaimActions.MapJsonKey("email_verified", "verified_email");

            options.Events.OnCreatingTicket = context =>
            {
                if (context.Identity is not null &&
                    !context.Identity.HasClaim(claim => claim.Type == ClaimTypes.Email) &&
                    context.User.TryGetProperty("email", out var emailClaim) &&
                    emailClaim.ValueKind == System.Text.Json.JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(emailClaim.GetString()))
                {
                    context.Identity.AddClaim(
                        new Claim(ClaimTypes.Email, emailClaim.GetString()!));
                }

                var verifiedEmail = TryGetGoogleEmailVerification(context.User);

                if (context.Identity is not null &&
                    verifiedEmail is not null &&
                    !context.Identity.HasClaim(claim => claim.Type == "email_verified"))
                {
                    context.Identity.AddClaim(
                        new Claim("email_verified", verifiedEmail));
                }

                return Task.CompletedTask;
            };

            options.Events.OnRemoteFailure = context =>
            {
                context.HandleResponse();
                context.Response.Redirect("/Login?externalLoginFailed=true");
                return Task.CompletedTask;
            };
        });
}

var facebookAppId = builder.Configuration["Authentication:Facebook:AppId"];
var facebookAppSecret = builder.Configuration["Authentication:Facebook:AppSecret"];

if (!string.IsNullOrWhiteSpace(facebookAppId) &&
    !string.IsNullOrWhiteSpace(facebookAppSecret))
{
    builder.Services.AddAuthentication()
        .AddFacebook("Facebook", options =>
        {
            options.AppId = facebookAppId;
            options.AppSecret = facebookAppSecret;
            options.SignInScheme = "MunPath.External";

            options.Events.OnRemoteFailure = context =>
            {
                context.HandleResponse();
                context.Response.Redirect("/Login?externalLoginFailed=true");
                return Task.CompletedTask;
            };
        });
}

builder.Services.AddAuthorization();
builder.Services.AddOptions();
builder.Services.AddHttpClient();
builder.Services.AddGlobalRateLimiting(builder.Environment);

var app = builder.Build();

// Keep the database schema in sync in every environment. The dashboard and
// other pages query tables and columns introduced by recent migrations.
await using (var migrationScope = app.Services.CreateAsyncScope())
{
    var dbContext = migrationScope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

    const string assessmentHistoryMigration =
        "20261118000000_AddAssessmentHistory";

    var knownMigrations = dbContext.Database.GetMigrations();

    if (!knownMigrations.Contains(
        assessmentHistoryMigration, StringComparer.Ordinal))
    {
        throw new InvalidOperationException(
            $"Database migration '{assessmentHistoryMigration}' is missing from this application build. Rebuild and restart MunPath.");
    }

    var pendingMigrations =
        await dbContext.Database.GetPendingMigrationsAsync();

    if (pendingMigrations.Any())
    {
        app.Logger.LogInformation(
            "Applying pending database migrations: {Migrations}",
            string.Join(", ", pendingMigrations));
    }

    await dbContext.Database.MigrateAsync();

    await MunPath.Services.Admin.AdminSeeder.SeedAsync(dbContext);

    app.Logger.LogInformation(
        "Database migrations are up to date.");
}

// Configure the HTTP request pipeline.
app.UseExceptionHandler("/Home/Error");

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();

// Security headers.
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] =
        "strict-origin-when-cross-origin";
    context.Response.Headers["Permissions-Policy"] =
        "camera=(), microphone=(), geolocation=()";
    context.Response.Headers["Content-Security-Policy"] =
        "base-uri 'self'; object-src 'none'; frame-ancestors 'none'";

    await next();
});

app.UseStatusCodePagesWithReExecute(
    "/Home/StatusCode", "?statusCode={0}");

app.UseRouting();
app.UseMiddleware<AttackSignalDetectionMiddleware>();
app.UseRateLimiter();
app.UseResponseCompression();

// CSS and JavaScript are requested with the asp-append-version token, so the
// URL changes whenever the file does. Caching them lets the browser keep them
// across dashboard page changes instead of revalidating every stylesheet and
// script on each navigation. Library files and images are not always versioned,
// so they get a shorter lifetime.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        var path = context.Context.Request.Path;

        if (path.StartsWithSegments("/css") || path.StartsWithSegments("/js"))
        {
            context.Context.Response.Headers.CacheControl =
                "public,max-age=31536000,immutable";
        }
        else if (path.StartsWithSegments("/lib") || path.StartsWithSegments("/Images"))
        {
            context.Context.Response.Headers.CacheControl =
                "public,max-age=604800";
        }
    }
});

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

static void LoadDotEnv(string path)
{
    if (!File.Exists(path))
    {
        return;
    }

    foreach (var rawLine in File.ReadLines(path))
    {
        var line = rawLine.Trim();

        if (line.Length == 0 || line.StartsWith('#'))
        {
            continue;
        }

        if (line.StartsWith("export ", StringComparison.Ordinal))
        {
            line = line[7..].TrimStart();
        }

        var separator = line.IndexOf('=');

        if (separator <= 0)
        {
            continue;
        }

        var key = line[..separator].Trim();
        var value = line[(separator + 1)..].Trim();

        if (value.Length >= 2 &&
            ((value[0] == '"' && value[^1] == '"') ||
             (value[0] == '\'' && value[^1] == '\'')))
        {
            value = value[1..^1];
        }

        if (Environment.GetEnvironmentVariable(key) is null)
        {
            Environment.SetEnvironmentVariable(key, value);
        }
    }
}

static string? TryGetGoogleEmailVerification(
    System.Text.Json.JsonElement user)
{
    foreach (var claimName in new[] { "email_verified", "verified_email" })
    {
        if (user.TryGetProperty(claimName, out var claim) &&
            claim.ValueKind is System.Text.Json.JsonValueKind.True
                or System.Text.Json.JsonValueKind.False)
        {
            return claim.ToString();
        }
    }

    return null;
}
