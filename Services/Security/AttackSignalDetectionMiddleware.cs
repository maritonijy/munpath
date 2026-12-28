using System.Security.Claims;
using System.Text.RegularExpressions;
using MunPath.Services.Security;

namespace MunPath.Middleware;

public sealed class AttackSignalDetectionMiddleware : IMiddleware
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(20);
    private static readonly (string Category, string AttackType, Regex Pattern)[] Patterns =
    [
        ("Injection", "SQL injection probe", new Regex(@"(?:union\s+select\b|(?:'|%27)\s*(?:or|and)\s+(?:'?\d+'?\s*=\s*'?\d+'?|true)|\b(?:sleep|benchmark)\s*\(|\binformation_schema\b|;\s*--|/\*)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout)),
        ("Injection", "NoSQL injection probe", new Regex(@"\$(?:ne|gt|gte|lt|lte|where|regex|expr)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout)),
        ("Injection", "OS command injection probe", new Regex(@"(?:;\s*(?:cat|whoami|id|curl|wget|sh|bash)\b|\|\s*(?:cat|sh|bash|curl|wget)\b|&&\s*(?:cat|whoami|id)\b|\$\([^)]{1,80}\))", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout)),
        ("Client-side", "Cross-site scripting probe", new Regex(@"(?:<\s*script\b|javascript\s*:|on(?:error|load|click)\s*=|<\s*iframe\b|document\.cookie)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout)),
        ("Client-side", "HTTP header injection probe", new Regex(@"(?:%0d%0a|%0a%0d|%0d|%0a)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout)),
        ("Authorization", "Path traversal probe", new Regex(@"(?:\.\.[/\\]|%2e%2e(?:%2f|/|\\)|%252e%252e)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout)),
        ("Server-side", "Server-side request forgery probe", new Regex(@"(?:169\.254\.169\.254|metadata\.google\.internal|localhost(?::|/)|127\.0\.0\.1|0\.0\.0\.0)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout)),
        ("Server-side", "XML external entity probe", new Regex(@"(?:<!DOCTYPE|<!ENTITY|SYSTEM\s+['""]file:)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout))
    ];

    private readonly SecurityAttackCounterService _counter;

    public AttackSignalDetectionMiddleware(SecurityAttackCounterService counter)
    {
        _counter = counter;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var requestTarget = $"{context.Request.Path}{context.Request.QueryString}";
        if (requestTarget.Length > 8192) requestTarget = requestTarget[..8192];
        requestTarget = DecodeTarget(requestTarget);

        foreach (var (category, attackType, pattern) in Patterns)
        {
            try
            {
                if (pattern.IsMatch(requestTarget))
                    await _counter.RecordAsync(
                        category,
                        attackType,
                        context.RequestAborted,
                        CurrentUserId(context),
                        SafeFeature(context),
                        "Detected");
            }
            catch (RegexMatchTimeoutException)
            {
                // Ignore a target that exceeds the small signature-check budget.
            }
        }

        await next(context);

        if (context.Response.StatusCode == StatusCodes.Status403Forbidden)
            await _counter.RecordAsync(
                "Authorization",
                "Forbidden response",
                context.RequestAborted,
                CurrentUserId(context),
                SafeFeature(context),
                "Forbidden response");
    }

    private static int? CurrentUserId(HttpContext context)
        => int.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : null;

    private static string SafeFeature(HttpContext context)
    {
        var displayName = context.GetEndpoint()?.DisplayName;
        return string.IsNullOrWhiteSpace(displayName)
            ? "Request pipeline"
            : displayName[..Math.Min(displayName.Length, 160)];
    }

    private static string DecodeTarget(string target)
    {
        try
        {
            return Uri.UnescapeDataString(Uri.UnescapeDataString(target));
        }
        catch (UriFormatException)
        {
            return target;
        }
    }
}
