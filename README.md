# CoreApi (.NET 10 Clean Architecture Core Template)

A clean, production-ready **.NET 10 Clean Architecture** backend template with PostgreSQL, OpenIddict (OAuth2/OIDC), RBAC Permissions, SignalR, Quartz, MassTransit, and Scalar OpenAPI.

---

## Included Core Modules

- **Architecture**: `Domain` → `Application` (MediatR, FluentValidation, Mapster) → `Infrastructure` (EF Core + Npgsql + Dapper + Interceptors) → `WebApi` (Minimal API Endpoints + SignalR + Scalar OpenAPI).
- **Auth & Identity**: OpenIddict (Password / Refresh Token / Authorization Code + PKCE), JWT Bearer, Access Token Blacklist, OTP, Forgot/Reset Password, Register/Verify Email, Social Login.
- **RBAC & User Management**: `Users`, `Roles`, `UserGroups`, `Policies`, `RolePolicies`, `Permissions`.
- **System & Cross-Cutting**:
  - `AuditLogs` (`AuditSaveChangesInterceptor` + `RemoveAuditLogCarryJob` via Quartz)
  - `Notifications` (`NotificationHub` via SignalR)
  - `FileAttachments` (Local / External / Azure Blob storage + ImageSharp)
  - `Email` (MassTransit + Postmark API + `MailEndpoint`)
  - `Common/Settings` & `Addresses` (Vietnam Provinces & Wards master data + seeder)
  - `GlobalExceptionHandler` (`ProblemDetails`), `CustomAuthorizationMiddlewareResultHandler`, `RateLimiter`, `HealthChecks` (`/health`), Serilog logging, Localization (`vi` / `en`).

---

## 1. Start infrastructure with Docker

### 1.1. Prerequisites

- **.NET 10 SDK**
- **Docker** and **Docker Compose** (or a local PostgreSQL instance)

### 1.2. Run `docker-compose.yml`

From the solution root folder (`CoreApi.sln`), run:

```bash
docker compose up -d
```

Default PostgreSQL connection:
- **Host/Port**: `localhost:5432`
- **User**: `postgres`
- **Password**: value of `POSTGRES_PASSWORD` in `docker-compose.yml`

---

## 2. Create database `core_api_db` (PostgreSQL)

Run after PostgreSQL is up:

```sql
CREATE DATABASE core_api_db;
```

Or via Docker CLI:

```bash
docker exec -it postgres-db psql -U postgres -c "CREATE DATABASE core_api_db;"
```

---

## 3. Configure `appsettings.json` / `appsettings.Development.json`

Update `ConnectionStrings.Default` (and `OpenIddictConfig` / `AppConfig` / `MailConfig` as needed):

```jsonc
{
  "ConnectionStrings": {
    "Default": "Host=127.0.0.1;Port=5432;Database=core_api_db;Username=postgres;Password=1;Ssl Mode=Prefer;Trust Server Certificate=true;Pooling=true;"
  }
}
```

Email is sent through [Postmark](https://postmarkapp.com). Set `MailConfig` (or the environment variables `MailConfig__ServerToken`, `MailConfig__SenderEmail`, ...):

- `ServerToken`: the API token of the Postmark server. While it is empty, no email is sent and an error is logged. `POSTMARK_API_TEST` makes Postmark validate each email without delivering it.
- `SenderEmail`: must be a sender signature or belong to a domain verified in Postmark.
- `MessageStream`: a transactional stream, `outbound` by default.

---

## 4. Run the application

```bash
dotnet restore CoreApi.sln
dotnet build CoreApi.sln --no-restore
dotnet run --project WebApi/WebApi.csproj
```

On startup in `Development` / `Staging`, the application will automatically:
1. Apply EF Core migrations (`InitialCreate`).
2. Seed default OpenIddict clients, roles, permissions, root admin user, default settings, and Vietnam address data.

Useful endpoints when running locally:
- **API Docs (Scalar)**: `/scalar/v1`
- **Health Check**: `/health`

---

## 5. Deploy to Production (PRD)

### Build & push Docker image

From the solution root folder:

```bash
docker build -t <YOUR_REGISTRY>/core-api-webapi:<TAG> -f WebApi/Dockerfile .
docker push <YOUR_REGISTRY>/core-api-webapi:<TAG>
```

### Run with `docker-compose.prod.yml`

```bash
docker compose -f docker-compose.prod.yml up -d
```

Make sure production environment variables are configured (e.g. `ASPNETCORE_ENVIRONMENT=Production`, `ASPNETCORE_URLS=http://+:8080`, `ConnectionStrings__Default`, `Cors__AllowedOrigins__0`, etc.).
