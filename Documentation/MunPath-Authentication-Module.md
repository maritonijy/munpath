# MunPath Authentication Module Documentation

## Introduction

The MunPath Authentication Module uses ASP.NET Core Cookie Authentication to manage user login sessions. Once a user successfully logs in, the system generates an encrypted authentication cookie that is stored in the browser. This cookie allows the application to identify the user on subsequent requests without requiring them to log in repeatedly.

The authentication implementation is based on Claims-Based Identity, enabling user information such as ID, name, and email to be accessed throughout the application.

## Authentication Architecture

### Authentication Flow

1. User submits login credentials.
2. System validates credentials against the database.
3. User claims are created.
4. ASP.NET Core generates an authentication cookie.
5. Browser stores the cookie.
6. Subsequent requests automatically include the cookie.
7. ASP.NET Core authenticates the user and populates `HttpContext.User`.

The result is a persistent authenticated session that can be used throughout the application.

## Configuration

### Cookie Authentication Registration

Authentication is configured within `Program.cs`.

```csharp
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";

        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;

        options.Cookie.Name = "MunPath.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });

builder.Services.AddAuthorization();
```

### Configuration Details

| Setting | Purpose |
|---|---|
| `LoginPath` | Redirects unauthenticated users to the login page |
| `AccessDeniedPath` | Redirects users when access is forbidden |
| `ExpireTimeSpan` | Defines cookie expiration period |
| `SlidingExpiration` | Extends session expiration when user remains active |
| `HttpOnly` | Prevents JavaScript access to the cookie |
| `SecurePolicy` | Restricts cookie transmission to HTTPS |
| `SameSite` | Provides protection against CSRF attacks |

### Middleware Registration

Authentication and authorization middleware must be registered in the correct order.

```csharp
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
```

> **Important Note:** `UseAuthentication()` must always execute before `UseAuthorization()`.

## Login Implementation

### User Validation

During login, the application verifies that the user exists and that the submitted credentials are valid.

Example:

```csharp
var user = await _context.Users
    .FirstOrDefaultAsync(u => u.Email == model.Email);

if (user == null)
{
    ModelState.AddModelError("", "Invalid email or password.");
    return View(model);
}
```

### Creating Claims

After successful validation, user information is stored in claims.

```csharp
var claims = new List<Claim>
{
    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
    new Claim(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
    new Claim(ClaimTypes.Email, user.Email)
};
```

**Stored User Information**

- User ID
- Full Name
- Email Address

These claims become available throughout the application after authentication.

### Creating the Claims Identity

```csharp
var claimsIdentity = new ClaimsIdentity(
    claims,
    CookieAuthenticationDefaults.AuthenticationScheme);
```

The claims identity represents the authenticated user within the application.

### Signing In the User

```csharp
await HttpContext.SignInAsync(
    CookieAuthenticationDefaults.AuthenticationScheme,
    new ClaimsPrincipal(claimsIdentity));
```

This operation generates an encrypted authentication cookie and sends it to the user's browser.

## Logout Implementation

Logout removes the authentication cookie and ends the user's session.

```csharp
[HttpPost]
[Authorize]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Logout()
{
    await HttpContext.SignOutAsync(
        CookieAuthenticationDefaults.AuthenticationScheme);

    return RedirectToAction("Login", "Account");
}
```

### Logout Process

When executed:

1. Authentication cookie is deleted.
2. User identity is cleared.
3. User is redirected to the Login page.

## Protecting Application Pages

Controllers or actions can be protected using the `Authorize` attribute.

```csharp
[Authorize]
public class DashboardController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
```

### Behavior

| User State | Result |
|---|---|
| Authenticated | Access Granted |
| Not Authenticated | Redirected to Login Page |

## Access Denied Page

Users lacking sufficient authorization are redirected to the Access Denied page.

```csharp
[HttpGet]
public IActionResult AccessDenied()
{
    return View();
}
```

Configured via:

```csharp
options.AccessDeniedPath = "/Account/AccessDenied";
```

## Accessing Current User Information

Authenticated user information can be retrieved from claims.

### User ID

```csharp
var userId =
    User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
```

### User Name

```csharp
var fullName =
    User.Identity?.Name;
```

### User Email

```csharp
var email =
    User.FindFirst(ClaimTypes.Email)?.Value;
```

## Using Authentication in Razor Views

### Display Logged-in User

```cshtml
Welcome, @User.Identity?.Name
```

### Check Authentication Status

```cshtml
@if (User.Identity?.IsAuthenticated ?? false)
{
    <span>Logged In</span>
}
```

### Display User Email

```cshtml
@User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value
```

## Session Management

### Expiration

```csharp
options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
```

The authentication cookie expires after 30 minutes of inactivity.

### Sliding Expiration

```csharp
options.SlidingExpiration = true;
```

When enabled, the expiration timer resets whenever the user actively interacts with the application.

This improves user experience by preventing unexpected logouts during active use.

## Security Features

### HTTP-Only Cookies

```csharp
options.Cookie.HttpOnly = true;
```

Prevents client-side JavaScript from reading authentication cookies.

### HTTPS Enforcement

```csharp
options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
```

Ensures cookies are transmitted only over secure HTTPS connections.

### SameSite Protection

```csharp
options.Cookie.SameSite = SameSiteMode.Lax;
```

Provides protection against Cross-Site Request Forgery (CSRF) attacks.

## Testing Authentication

A temporary endpoint can be created to verify authentication functionality.

```csharp
[Authorize]
public IActionResult WhoAmI()
{
    return Content($@"
User ID: {User.FindFirst(ClaimTypes.NameIdentifier)?.Value}
Name: {User.Identity?.Name}
Email: {User.FindFirst(ClaimTypes.Email)?.Value}
");
}
```

Expected output:

```text
User ID: 1
Name: Juan Dela Cruz
Email: juan@email.com
```

## Conclusion

The MunPath authentication system uses ASP.NET Core Cookie Authentication to provide secure, persistent, and claims-based user authentication.

The implementation includes:

- Secure encrypted authentication cookies
- Claims-based identity management
- Login and logout functionality
- Route protection using `[Authorize]`
- Automatic login redirection
- Access denied handling
- Session expiration management
- HTTPS and CSRF protection mechanisms

This design provides a maintainable and secure foundation for user authentication throughout the MunPath application.
