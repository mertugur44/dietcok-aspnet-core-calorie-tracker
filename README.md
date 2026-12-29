# DietCok – Calorie and Nutrition Tracker (ASP.NET Core)

[![CI](https://github.com/mertugur44/dietcok-aspnet-core-calorie-tracker/actions/workflows/ci.yml/badge.svg)](https://github.com/mertugur44/dietcok-aspnet-core-calorie-tracker/actions/workflows/ci.yml)

**DietCok** is a web application that allows users to track their daily calorie and macronutrient intake, set personal nutrition targets, and monitor their nutritional progress through daily and monthly views.

The application is built with **ASP.NET Core MVC and C# (.NET 10)**, using **Entity Framework Core 10** for data access (SQL Server 2022 with EF Core Migrations as the primary database, and SQLite for zero-setup local runs), a DI service layer, hybrid Cookie + Admin JWT authentication, automated unit/integration tests, and a REST API for food data management.

## Key Features

- User registration (minimum 8-character password, concurrency-safe duplicate username handling), login, and POST-only logout
- Hybrid authentication: Cookie Authentication for MVC web pages and Admin-role Bearer JWT (`POST /api/auth/token`) for Food API writes
- CSRF protection (`AutoValidateAntiforgeryToken`), built-in ASP.NET Core rate limiting on authentication endpoints, and BCrypt password hashing
- Personalized calorie, protein, carbohydrate, and fat targets with server-side validation
- Meal-based food tracking for breakfast, lunch, dinner, and snacks with both `.` and `,` decimal separator parsing
- Uniform calorie rounding (`MidpointRounding.AwayFromZero`) across meal, daily, and monthly totals
- Monthly calendar with color-coded calorie tracking and macro goal indicators
- Food REST API with DTOs, RFC 7807 `ProblemDetails`, Swagger / OpenAPI (Bearer support), and `DeleteBehavior.Restrict` (`409 Conflict` when deleting a food in use)
- Automated xUnit unit tests (`[Theory]` boundary cases) and `WebApplicationFactory` + Testcontainers SQL Server 2022 integration tests, plus a Postman collection
- Optimized daily and monthly consumption queries with covering index, Query Store benchmarks, Extended Events slow-query capture, least-privilege SQL Server user setup, and SSIS Excel food import

## Technology Stack

| Area | Technologies |
| --- | --- |
| Backend | C#, .NET 10, ASP.NET Core MVC, Built-in Rate Limiting |
| Architecture | MVC + DI Service Layer, DTOs, RFC 7807 `ProblemDetails` |
| Data Access | Entity Framework Core 10, EF Core Migrations, LINQ |
| Database | SQL Server 2022 Developer (primary), SQLite (zero-setup default), T-SQL |
| Local SQL Server | Docker (`mcr.microsoft.com/mssql/server:2022-latest`) |
| Performance & Ops | Covering Index, Actual Execution Plans, Query Store, Extended Events, SQL Server Profiler, Least-Privilege SQL Login |
| Data Import | SQL Server Integration Services (SSIS 2022), Excel, OLE DB |
| Frontend | Razor Views, HTML, CSS, JavaScript, jQuery, Select2 |
| Authentication & Security | Cookie Auth (MVC), JWT Bearer + RBAC (`Admin`/`User`, API), BCrypt.Net-Next, Antiforgery (CSRF) |
| API & Testing | REST API, Swagger / OpenAPI, xUnit, `WebApplicationFactory`, Testcontainers.MsSql, Coverlet, Postman / Newman |
| CI | GitHub Actions (`ubuntu-latest`), Cobertura + ReportGenerator coverage reports |

## System Architecture

Controllers stay thin and delegate business rules, user resolution, calculations, and validation to scoped services registered via Dependency Injection. Services use `CalorieTrackerContext` directly without an unnecessary repository wrapper.

```text
Razor Views (Cookie Auth) / API Clients (Anonymous GET, Admin JWT POST/DELETE)
                                      ↓
                                 Controllers
                                      ↓
           DI Service Layer (Account, CurrentUser, Profile, Dashboard, Food, JwtToken)
                                      ↓
                 Entity Framework Core 10 (CalorieTrackerContext)
                                      ↓
            SQL Server 2022 (EF Core Migrations)  |  SQLite (EnsureCreated)
```

## Data Model

| Entity | Description |
| --- | --- |
| `User` | Account credentials (BCrypt hash), `Role` (`User` / `Admin`), and daily calorie and macro targets |
| `Food` | Food name, calories per 100g, and optional protein, carbohydrate, and fat values |
| `Consumption` | Food consumption records linked to `User` (`Cascade`) and `Food` (`Restrict`) |

## Authentication and Security

- **MVC Web Application:** Uses Cookie Authentication (`HttpOnly`, `SameSite=Lax`, `SecurePolicy=SameAsRequest`), `[AutoValidateAntiforgeryToken]` across all MVC POST forms, POST-only `/Account/Logout`, minimum 8-character passwords on registration, and a working `/Home/Error` error page.
- **REST API (`FoodApiController` & `AuthApiController`):**
  - `GET /api/FoodApi` and `GET /api/FoodApi/{id}` are publicly readable.
  - `POST /api/auth/token` authenticates credentials and issues a signed HMAC-SHA256 JWT containing user ID, username, and role claims.
  - `POST /api/FoodApi` and `DELETE /api/FoodApi/{id}` require `Authorization: Bearer <token>` with the `Admin` role (`401` when unauthenticated, `403` for non-admin users, `400` for invalid payloads, `409` when deleting a food referenced by any consumption). All API error responses use RFC 7807 `ProblemDetails` (`application/problem+json`).
- **Rate Limiting:** Built-in ASP.NET Core fixed-window rate limiting (`429 Too Many Requests`) protects `POST /Account/Login` and `POST /api/auth/token` (configurable via `RateLimiting:AuthPermitLimit` and `RateLimiting:AuthWindowSeconds`).

## SQL Server Performance

The daily and monthly dashboards filter consumption records by user and date. A covering index on `(UserId, Date, MealType) INCLUDE (FoodId, Amount)` supports both queries, with a read-only daily query and a six-column monthly projection.

### Original Benchmark (24 December 2026 — .NET 8 / EF Core 8)

Measured on **1,495,040 synthetic consumption records** (256 users, 12 foods, 730 days, checksum `-13535404243`) on SQL Server 2022 Developer (`16.0.4335.5`). Each value is the mean of 40 application requests after five warm-up requests via Query Store (database-side query time, not end-to-end HTTP latency):

| Query | CPU time (ms) | Execution time (ms) | Logical reads | Read reduction |
| --- | ---: | ---: | ---: | ---: |
| Daily | 120.576 → 0.085 | 10.617 → 0.086 | 9,121 → 19 | 99.79% |
| Monthly | 177.467 → 0.380 | 16.410 → 0.381 | 9,601 → 502 | 94.77% |

See [docs/database-performance-report.md](docs/database-performance-report.md) for actual execution plans, Query Store details, SQL Server Profiler traces, and reproduction steps.

### Post-Refactoring Re-verification (30 December 2026 — .NET 10 / EF Core 10 + Service Layer)

Re-measured after the .NET 10 upgrade, EF Core Migrations, service layer extraction, and security hardening using the identical 1,495,040-row dataset (checksum `-13535404243`) and 5 warm-up + 40 measured application requests on SQL Server 2022 Developer (`16.0.4335.5`):

| Query | CPU time (ms) | Execution time (ms) | Logical reads | Target Ceiling |
| --- | ---: | ---: | ---: | ---: |
| Daily (`/day/2025-03-15`) | 0.1372 | 0.1374 | 19 | ≤ 19 |
| Monthly (`/dashboard?year=2025&month=3`) | 0.9562 | 0.9565 | 10 | ≤ 502 |

See [docs/stage-3-sqlserver-verification.md](docs/stage-3-sqlserver-verification.md) for full details.

## Excel Import with SSIS

The [SSIS package](ssis/FoodImport.dtsx) loads Excel data into a SQL Server staging table and executes T-SQL validation and duplicate-handling procedures (`ssis/setup.sql`) supporting both decimal commas and decimal points.

- **Sample workbook (16 rows, 24 December 2026):** Run 1 imported `6` rows, rejected `8`, and skipped `2` duplicates; three repeat runs inserted `0` rows (`18` total foods).
- **Scale test (10,000 deterministic rows, 30 December 2026):** Generated reproducibly via [ssis/generate_scale_workbook.py](ssis/generate_scale_workbook.py) (`8,500` unique valid, `1,000` invalid, `500` duplicates). Run 1 inserted `8,500` rows, rejected `1,000`, and skipped `500` duplicates in `3,164.96 ms`; Runs 2 and 3 inserted `0` rows (`9,000` duplicates, `1,000` rejected) in `2,252.04 ms` and `2,084.16 ms` (`8,512` total foods, `0` duplicate names).

See [ssis/README.md](ssis/README.md) and [docs/stage-3-sqlserver-verification.md](docs/stage-3-sqlserver-verification.md) for setup and execution steps.

## Running the Application

### Requirements

- .NET 10 SDK
- Git
- Docker (required for Testcontainers SQL Server integration tests and optional local SQL Server)

### Quick Start (SQLite)

Clone the repository and run the application:

```bash
git clone https://github.com/mertugur44/dietcok-aspnet-core-calorie-tracker.git
cd dietcok-aspnet-core-calorie-tracker
dotnet restore CalorieTracker.sln
dotnet run
```

SQLite is the default provider (`calorietracker.db`). On first startup, `DbInitializer` creates the schema and seeds the 12 default foods. Swagger UI is available at `/swagger`.

> **Upgrading from an older SQLite database:** If you have an existing `calorietracker.db` created before user roles were added (missing the `Users.Role` column), the application refuses to start with an explicit error instead of deleting your file automatically. Back up or remove the old `.db` file and restart the application to recreate it.

### API JWT and Initial Admin Configuration

`POST /api/FoodApi` and `DELETE /api/FoodApi/{id}` require an `Admin` Bearer JWT from `POST /api/auth/token`. Store the signing key (at least 32 bytes) and optional initial admin credentials outside the repository using .NET User Secrets (Development) or environment variables (`Jwt__SigningKey`, `AdminSeed__Username`, `AdminSeed__Password`):

```powershell
@{
    'Jwt:SigningKey'     = Read-Host "JWT signing key (32+ chars)"
    'AdminSeed:Username' = Read-Host "Initial admin username"
    'AdminSeed:Password' = Read-Host "Initial admin password (8+ chars)"
} | ConvertTo-Json | dotnet user-secrets set
```

If `AdminSeed:Username` already belongs to a non-admin account, startup stops with an error and will never elevate that account to `Admin`.

### SQL Server Development, Migrations, and Least-Privilege Runtime

Store the SQL Server connection string outside the repository with .NET User Secrets (or `ConnectionStrings__SqlServer` in non-development environments):

```powershell
Read-Host "SQL Server connection string" | ForEach-Object {
    @{ 'ConnectionStrings:SqlServer' = $_ } | ConvertTo-Json | dotnet user-secrets set
}
```

Run with SQL Server in Development mode (applies EF Core Migrations on startup by default):

```powershell
dotnet run -- --environment Development --Database:Provider=SqlServer
```

#### Separating Migrations and Using a Least-Privilege SQL Server Login

For least-privilege operation, run EF Core migrations with a privileged migration account and run the web application with a DML-only login:

1. Apply migrations using the local `dotnet-ef` tool:

   ```powershell
   dotnet tool restore
   $env:ConnectionStrings__SqlServer = "<privileged-migration-connection-string>"
   dotnet tool run dotnet-ef database update
   ```

2. Create the restricted runtime login and user (`SELECT`, `INSERT`, `UPDATE`, `DELETE` on `SCHEMA::dbo` only; no DDL permissions) using [scripts/sqlserver/create-app-user.sql](scripts/sqlserver/create-app-user.sql):

   ```powershell
   sqlcmd -S 127.0.0.1,14333 -U sa -C -b `
     -v DatabaseName="DietCok" AppLoginName="dietcok_app" AppLoginPassword="<strong-password>" `
     -i scripts/sqlserver/create-app-user.sql
   ```

3. Start the application with the restricted login and `Database:RunMigrationsOnStartup=false`:

   ```powershell
   dotnet run -- --Database:Provider=SqlServer --Database:RunMigrationsOnStartup=false
   ```

#### Slow-Query Monitoring with Extended Events

Use [scripts/sqlserver/slow-query-xevents.sql](scripts/sqlserver/slow-query-xevents.sql) to start a lightweight `ring_buffer` Extended Events session capturing `rpc_completed` and `sql_batch_completed` queries exceeding `200 ms`, inspect captured statements, and drop the session afterward.

## Testing and Verification

### Automated Test Suite (xUnit + Testcontainers)

With Docker running (used by `Testcontainers.MsSql` to spin up a clean SQL Server 2022 container automatically), run the full solution test suite:

```bash
dotnet test CalorieTracker.sln --configuration Release
```

The suite includes:
- **`CalorieTracker.UnitTests` (58 tests):** `[Theory]` boundary tests for calorie/macro calculations, decimal separator parsing, year/month validation, meal types, password length, and nutrition goal ranges.
- **`CalorieTracker.IntegrationTests` (48 tests):** End-to-end tests on real SQL Server 2022 and SQLite covering registration (including concurrent duplicate safety and binary case-sensitivity), login, POST-only logout, authorization redirects, CSRF protection, rate limiting (`429`), input validation (`400`), `/Home/Error`, Admin JWT vs non-admin (`403`) vs anonymous (`401`), `DeleteBehavior.Restrict` (`409 Conflict`), cross-user isolation, non-elevation of existing users by `AdminSeed`, legacy SQLite schema detection, decimal separator handling (`1.1` and `1,1` with consistent `98 kcal` totals), and EF Core migration + covering index verification.

GitHub Actions (`.github/workflows/ci.yml`) runs the full build, test suite, and Cobertura/ReportGenerator code coverage report (excluding `Data/Migrations` via `coverlet.runsettings`) on every push and pull request.

### Postman API Collection

Import [postman/DietCok.postman_collection.json](postman/DietCok.postman_collection.json) into Postman or execute it with Newman (supply credentials via runtime variables; no real passwords or tokens are stored in the collection):

```bash
npx --yes newman run postman/DietCok.postman_collection.json \
  --env-var "baseUrl=http://localhost:5000" \
  --env-var "adminUsername=<admin>" \
  --env-var "adminPassword=<admin-password>" \
  --env-var "userUsername=<user>" \
  --env-var "userPassword=<user-password>"
```

Verified locally with Newman: **16/16 requests** and **32/32 assertions** passed (`0` failures).

## Repository Structure

```text
.config/               Local dotnet tool manifest (dotnet-ef)
.github/workflows/     GitHub Actions CI and code coverage workflow
Controllers/           Thin MVC and REST API controllers (Account, Dashboard, Profile, Home, FoodApi, AuthApi)
Data/                  CalorieTrackerContext, DbInitializer, design-time factory, and SQL Server EF Core Migrations
Models/                Entities, ViewModels, and API DTOs
Services/              DI business logic services, JWT token service, NutritionCalculator, and InputValidator
Views/                 Razor Views (Account, Dashboard, Profile, Home/Error, Shared)
postman/               Postman v2.1 API collection with automated pm.test assertions
tests/
├── CalorieTracker.UnitTests/
└── CalorieTracker.IntegrationTests/
docs/                  SQL Server performance reports and actual execution plans
scripts/               Benchmark scripts, covering index, Extended Events, and least-privilege user scripts
ssis/                  SSIS package, sample workbook, deterministic 10k scale generator, and SQL scripts
wwwroot/               Static CSS and image assets
```

## Project Report

[View the Original Academic Project Report](./DIETCOK_ASPNET_FINAL_REPORT.pdf)

## Related Project

[DietCok – Spring Boot Calorie Tracker](https://github.com/mertugur44/dietcok-spring-boot-calorie-tracker)
