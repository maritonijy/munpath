# Google and Facebook External Login Setup

This guide explains how to configure Google and Facebook sign-in for MunPath's ASP.NET Core MVC application.

> **Architecture note:** MunPath uses ASP.NET Core authentication handlers and its existing PostgreSQL database (hosted on Neon). Better Auth is a JavaScript/TypeScript library and is not used by this ASP.NET implementation.

## What the implementation does

- Shows Google and Facebook sign-in buttons on the **login page** once the corresponding provider credentials are configured. Social sign-in buttons are intentionally not shown on the registration page.
- Redirects the browser to the selected provider using ASP.NET Core's OAuth handler.
- Receives the provider callback at `/signin-google` or `/signin-facebook`.
- Uses a short-lived `MunPath.External` cookie during the external sign-in round-trip, then creates MunPath's normal `MunPath.Auth` cookie after a successful callback.
- Looks up a linked provider account by its stable provider user ID. If it is not linked, the app looks up a MunPath user by email and links that account, or creates a new Student account.
- Requires Google to provide an email and a verified-email claim. Facebook sign-in requires an email to be returned; Facebook does not use the Google verification-claim check.
- Stores provider ID links in the `external_logins` table. It does not store provider access tokens.

The login callback and provider configuration are in `Controllers/LoginController.cs` and `Program.cs`. The link model is `Models/User/ExternalLoginModel.cs`.

## Prerequisites

- A working MunPath development environment and configured PostgreSQL/Neon connection.
- An HTTPS local launch profile. Check `Properties/launchSettings.json` or the URL printed by `dotnet run`; use the actual HTTPS port rather than assuming one.
- A Google Cloud project for Google sign-in, and/or a Meta app for Facebook sign-in.
- The `external_logins` migration applied to the same database used by the running app.

## 1. Determine the callback URLs

The OAuth handlers use these callback paths:

| Provider | Callback path |
|---|---|
| Google | `/signin-google` |
| Facebook | `/signin-facebook` |

Combine the path with the exact scheme, host, and port used by the running app. For example, if the browser is using `https://localhost:7278`, the URLs are:

```text
https://localhost:7278/signin-google
https://localhost:7278/signin-facebook
```

These callback URLs are endpoints handled by ASP.NET Core middleware; they are **not pages that need to be created**.

The URI must match exactly. `http` and `https`, different ports, hostnames, or callback paths are different URIs. If a provider shows a `redirect_uri_mismatch` error, use the exact `redirect_uri` shown in its error details.

## 2. Configure Google OAuth

1. In [Google Cloud Console](https://console.cloud.google.com/), select or create a project.
2. Configure the OAuth consent screen / Google Auth Platform branding and audience. Request the user's basic profile and email information.
3. Create an OAuth client with application type **Web application**.
4. Under **Authorized redirect URIs**, add the exact local callback URL, such as:

   ```text
   https://localhost:7278/signin-google
   ```

5. If Google asks for an **Authorized JavaScript origin**, enter only the origin, with no path, for example:

   ```text
   https://localhost:7278
   ```

   The callback URL with `/signin-google` belongs under **Authorized redirect URIs**, not JavaScript origins.
6. Copy the OAuth **Client ID** and **Client secret**. Keep the secret private.
7. If the consent screen is in **Testing** mode, add each account that needs to test sign-in to the OAuth audience's **Test users** list.

For production, add the matching deployed HTTPS origin and callback URI to the same web OAuth client (or to the production client you configure for deployment).

## 3. Configure Facebook Login

1. In [Meta for Developers](https://developers.facebook.com/), create/select an app and add the **Facebook Login** product.
2. Configure Facebook Login for the web and add the exact callback URL to **Valid OAuth Redirect URIs**, for example:

   ```text
   https://localhost:7278/signin-facebook
   ```

3. Enable/request the `email` permission and configure the app's required contact, privacy-policy, and app-domain settings.
4. During development, make sure the Facebook account is permitted to use the app (for example, as an app administrator, developer, tester, or an account allowed by the app's mode).
5. Copy the **App ID** and **App Secret**. Keep the secret private.

Facebook may not return an email address for every account. MunPath cannot create or link an account through Facebook if the provider does not return one.

For production, add the deployed HTTPS callback URL and complete any Meta review or app-mode requirements that apply.

## 4. Store credentials locally

Run these commands from the project directory (`C:\Users\Lenovo\MunPathProject` in the current workspace). Replace the quoted text with the real value; **do not type angle-bracket placeholders**. Configure Google, Facebook, or both.

```powershell
dotnet user-secrets set "Authentication:Google:ClientId" "paste-your-google-client-id"
dotnet user-secrets set "Authentication:Google:ClientSecret" "paste-your-google-client-secret"

dotnet user-secrets set "Authentication:Facebook:AppId" "paste-your-facebook-app-id"
dotnet user-secrets set "Authentication:Facebook:AppSecret" "paste-your-facebook-app-secret"
```

The project already has a `UserSecretsId`. User Secrets are for local development; they are not committed with the application source. Do not paste provider secrets into chat, source files, or committed `appsettings*.json`.

To inspect which keys are present (without printing their values), run:

```powershell
dotnet user-secrets list
```

To remove a provider's local credentials:

```powershell
dotnet user-secrets remove "Authentication:Google:ClientId"
dotnet user-secrets remove "Authentication:Google:ClientSecret"
dotnet user-secrets remove "Authentication:Facebook:AppId"
dotnet user-secrets remove "Authentication:Facebook:AppSecret"
```

## 5. Apply the database migration

The external provider-to-user links are stored in the `external_logins` PostgreSQL table. Apply the included migration to the Neon database configured for the current environment:

```powershell
dotnet ef database update
```

Before applying it, verify that the app is pointed at the intended database. In Development, check the effective `ConnectionStrings:DefaultConnection` value from the configured secrets/environment. In deployment, configure the corresponding environment variable, usually `ConnectionStrings__DefaultConnection`.

The migration is `Migrations/20261026131008_AddExternalLogins.cs`. The migration command updates the database selected by the app's effective connection string; it does not update every Neon branch or database automatically.

## 6. Start and test

1. Restart MunPath after saving credentials.
2. Start it with the HTTPS profile and open the login page at the HTTPS URL printed by the app.
3. A provider button is enabled only when **both** configuration values for that provider are present. A missing provider's button remains disabled.
4. Click Google or Facebook, approve the requested profile/email access, and allow the browser to return to MunPath.
5. On the first successful sign-in, the app creates or links the user and redirects to Home. Later sign-ins use the saved provider link.

The existing email/password login remains available. Social sign-in uses the same MunPath application cookie after the provider callback.

## Troubleshooting

### Button is disabled

Check that both credentials for that provider were set using the exact key names above, then restart the app. For Google, the keys are `Authentication:Google:ClientId` and `Authentication:Google:ClientSecret`. For Facebook, they are `Authentication:Facebook:AppId` and `Authentication:Facebook:AppSecret`.

### Google says `redirect_uri_mismatch`

Open the error details and copy the exact `redirect_uri`. Register that exact URL in Google Cloud Console under **Authorized redirect URIs**. Do not put a path under **Authorized JavaScript origins**. Make sure the OAuth client ID configured in User Secrets belongs to the Google client where the URI was added.

### Provider says origin URI contains a path

An origin contains scheme, hostname, and optional port only, for example `https://localhost:7278`. Register `/signin-google` or `/signin-facebook` only in the provider's redirect/callback URI field.

### MunPath reports that Google returned no email

Make sure the Google consent screen requests email access. Revoke MunPath's connection in the affected Google account's third-party connections, sign in again, and grant the requested access. Check the server logs for the claim type names recorded by the callback; they do not contain the email value or tokens.

### `relation "external_logins" does not exist`

Apply the migration with `dotnet ef database update` using the same connection string and environment as the running app. Check that the migration appears in `__EFMigrationsHistory` for the selected Neon database.

### Callback returns to the login page with an error

Confirm the local callback URL is registered exactly, the app uses HTTPS, the credentials belong to the selected provider app, and the provider allows the account to test the app. Review the application logs for the specific callback failure.

## Security notes

- Keep Client Secrets and App Secrets private. Rotate them in the provider console if exposed.
- Use HTTPS for local and production OAuth callbacks.
- Do not disable Google's verified-email check to work around a missing or unverified email claim.
- External identities are linked by provider name and stable provider key, with a database uniqueness constraint. User accounts are matched by email when the provider identity has not yet been linked.
- The external sign-in cookie is short-lived; the authenticated application cookie is issued only after the callback succeeds.
