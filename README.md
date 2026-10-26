# MunPath

## Overview
MunPath is a web application built with **ASP.NET Core MVC**, **Entity Framework Core**, and **Supabase PostgreSQL**. It is designed with a structured architecture to support maintainability, data management, and future feature development.

## Technologies
- C#
- ASP.NET Core MVC
- Entity Framework Core
- Supabase PostgreSQL
- Razor Views

## Features
- User and role management models
- Signup-related DTOs, mapping, and service logic
- Password hashing and email-verification status handling
- Database relationships and schema migrations

*Features listed should be verified against the current implementation.*

## Project Structure
- `Controllers/` — Handles application requests.
- `Models/` — Defines application data models.
- `DTOs/` — Structures request and response data.
- `Services/` — Contains application logic.
- `Mappers/` — Converts between DTOs and models.
- `Data/` — Handles database-related configuration.
- `Migrations/` — Tracks database schema changes.
- `Views/` — Contains the application's user interface.
- `Extensions/` — Provides reusable extension methods and helpers.

## Getting Started

### Prerequisites
- Compatible .NET SDK
- Git
- Access to the configured PostgreSQL database

### Run Locally
```bash
dotnet restore
dotnet build
dotnet run
```

Configure the database connection before running the application. Keep credentials and other secrets out of source control.

### Google and Facebook sign-in

The login page enables each provider when its credentials are configured. Create OAuth apps in Google Cloud Console and Meta for Developers, then add these callback URLs to each provider:

- Google: `https://localhost:<your-https-port>/signin-google`
- Facebook: `https://localhost:<your-https-port>/signin-facebook`

Use the same callback paths with your deployed HTTPS domain in production. Google OAuth consent settings and Facebook Login permissions must allow the app and the `email` permission.

Store credentials in .NET User Secrets for local development:

```powershell
dotnet user-secrets set "Authentication:Google:ClientId" "<google-client-id>"
dotnet user-secrets set "Authentication:Google:ClientSecret" "<google-client-secret>"
dotnet user-secrets set "Authentication:Facebook:AppId" "<facebook-app-id>"
dotnet user-secrets set "Authentication:Facebook:AppSecret" "<facebook-app-secret>"
```

For production, provide the equivalent `Authentication__Google__ClientId`, `Authentication__Google__ClientSecret`, `Authentication__Facebook__AppId`, and `Authentication__Facebook__AppSecret` environment variables. After deploying the code, apply the external-login table migration to the configured Neon/PostgreSQL database:

```powershell
dotnet ef database update
```

OAuth users are matched to accounts by provider identity and email; matching existing email accounts are linked. Google sign-in requires Google's verified-email claim.

## Project Status
MunPath is under development. Features, requirements, and implementation details may evolve as development continues.
