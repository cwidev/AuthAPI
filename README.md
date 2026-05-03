# AuthAPI

A production-ready ASP.NET Core authentication API featuring JWT access tokens, refresh token rotation, Google OAuth, email verification, and brute-force protection.

Built as a standalone auth service — designed to be consumed by any frontend or mobile client.

---

## Features

- **JWT authentication** with short-lived access tokens and rotating refresh tokens stored in HttpOnly cookies
- **Google OAuth 2.0** — sign in with Google, auto-creates account on first login
- **Email verification** on registration with expiring tokens
- **Password reset** via email with single-use tokens
- **Brute-force protection** — account lockout after 5 failed login attempts
- **Rate limiting** on all auth endpoints (10 req/min)
- **FluentValidation** on all request bodies
- **Global exception handling** with structured error responses

---

## Architecture

Three focused services with clear single responsibilities:

```
AuthService          — local auth flows (register, login, logout, refresh, password reset)
GoogleOAuthService   — Google OAuth token exchange and user provisioning
TokenService         — JWT generation, refresh token issuance and hashing
```

Tokens are stored in **HttpOnly + Secure + SameSite=Strict cookies** — never exposed to JavaScript.

Refresh tokens are **hashed (SHA-256) before storage** so a compromised database cannot be used to hijack sessions. Tokens are rotated on every refresh.

---

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core (.NET 10) |
| Database | PostgreSQL via Entity Framework Core |
| Authentication | JWT (System.IdentityModel.Tokens.Jwt) |
| Password hashing | BCrypt.Net |
| Email | MailKit (SMTP) |
| Validation | FluentValidation |
| ORM | EF Core with Npgsql |

---

## Getting Started

### Prerequisites

- .NET 10 SDK
- PostgreSQL
- SMTP credentials (e.g. Gmail App Password)
- Google OAuth credentials (for OAuth endpoints)

### Configuration

Create `AuthAPI/appsettings.json` (gitignored) with:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=authapi;Username=postgres;Password=yourpassword"
  },
  "TokenSettings": {
    "Secret": "your-256-bit-secret-key",
    "Issuer": "AuthAPI",
    "Audience": "AuthAPIClient",
    "AccessTokenExpirationMinutes": 15,
    "RefreshTokenExpirationDays": 30
  },
  "GoogleOAuth": {
    "ClientId": "your-google-client-id",
    "ClientSecret": "your-google-client-secret",
    "TokenEndpoint": "https://oauth2.googleapis.com/token"
  },
  "Email": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "Username": "your@gmail.com",
    "Password": "your-app-password",
    "FromAddress": "your@gmail.com",
    "FromName": "YourApp",
    "BaseUrl": "https://yourfrontend.com"
  }
}
```

### Run

```bash
dotnet ef database update
dotnet run --project AuthAPI
```

Interactive API docs available at `https://localhost:{port}/openapi` in development.

---

## API Endpoints

All endpoints are prefixed with `/api/auth` and rate-limited to 10 requests/minute.

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/register` | Register with email, username, password |
| POST | `/login` | Login — sets access + refresh token cookies |
| POST | `/refresh` | Rotate refresh token — issues new cookie pair |
| POST | `/logout` | Revoke refresh token, clear cookies |
| GET | `/verify-email?token=` | Verify email address from link |
| POST | `/forgot-password` | Send password reset email |
| POST | `/reset-password` | Reset password with token from email |
| POST | `/oauth-callback` | Complete Google OAuth flow |

Tokens are set as HttpOnly cookies — no token handling required on the client.

---

## Project Structure

```
AuthAPI/
├── Controllers/        — HTTP layer, cookie handling
├── Services/
│   └── Auth/           — AuthService, TokenService, GoogleOAuthService
├── Repositories/       — EF Core data access
├── Entities/           — Database models (User, RefreshToken)
├── Dto/                — Request/response shapes
├── Models/
│   ├── Auth/           — Internal domain models
│   └── Settings/       — IOptions<T> configuration classes
├── Validators/         — FluentValidation rules
├── Middleware/         — Global exception handler
└── Exceptions/         — Domain exception hierarchy
AuthAPI.Tests/
└── Services/           — Unit tests for all service logic
```
