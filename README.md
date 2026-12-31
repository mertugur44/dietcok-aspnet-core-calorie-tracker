# DietCok — Calorie & Nutrition Tracker (ASP.NET Core)

DietCok is a full-stack web application designed to track daily calorie and macronutrient intake, manage personalized nutrition goals and monitor nutritional progress through daily and monthly dashboards.

Built with ASP.NET Core MVC, C#, .NET 10 and Entity Framework Core, the project combines nutrition tracking with SQL Server performance optimization, SSIS-based ETL processes, secure REST APIs and automated testing.

Originally developed as an academic software engineering project, DietCok was subsequently enhanced with a service-oriented application layer, database migrations, security controls and measurable database performance improvements.

## Application Preview

### Monthly Nutrition Dashboard

![Monthly Nutrition Dashboard](docs/screenshots/monthly-dashboard.png)

### Daily Calorie & Meal Tracking

![Daily Calorie and Meal Tracking](docs/screenshots/daily-tracking.png)

### Authentication & Personal Nutrition Goals

| Login | Profile & Nutrition Goals |
| :---: | :---: |
| [![Login](docs/screenshots/login.png)](docs/screenshots/login.png) | [![Profile Goals](docs/screenshots/profile-goals.png)](docs/screenshots/profile-goals.png) |

## Key Features

| Feature | Description |
| --- | --- |
| Monthly Dashboard | Calendar-based nutrition tracking with color-coded calorie indicators |
| Daily Nutrition Tracking | Calorie, protein, carbohydrate and fat calculations |
| Meal Management | Food consumption tracking across breakfast, lunch, dinner and snacks |
| Personalized Goals | Configurable daily calorie and macronutrient targets |
| User Management | Registration, login, logout and user-specific nutrition records |
| REST API | Food data management with Swagger/OpenAPI and role-based authorization |
| Database Optimization | Covering indexes, execution plan analysis and Query Store benchmarks |
| ETL Pipeline | Excel-to-SQL Server food data import with validation and duplicate handling |
| Automated Testing | Unit, integration and API tests with continuous integration |

## Technology Stack

| Layer | Technologies |
| --- | --- |
| Backend | C#, .NET 10, ASP.NET Core MVC |
| Frontend | Razor Views, HTML, CSS, JavaScript, jQuery, Select2 |
| Architecture | MVC, Dependency Injection, Service Layer, DTOs |
| Data Access | Entity Framework Core 10, LINQ, EF Core Migrations |
| Database | SQL Server 2022, SQLite, T-SQL |
| Database Performance | Covering Indexes, Actual Execution Plans, Query Store, SQL Server Profiler, Extended Events |
| ETL & Data Integration | SSIS 2022, Excel, OLE DB, Staging Tables |
| Authentication & Security | Cookie Authentication, JWT Bearer, RBAC, BCrypt, CSRF Protection, Rate Limiting |
| API Documentation | REST API, Swagger, OpenAPI, RFC 7807 ProblemDetails |
| Testing | xUnit, WebApplicationFactory, Testcontainers, Postman, Newman |
| Code Coverage | Coverlet, Cobertura, ReportGenerator |
| Infrastructure & CI | Docker, GitHub Actions |

## System Architecture

```mermaid
flowchart TD
    Web["Razor Views - Web Application"]
    API["REST API Clients / Swagger"]

    Web -->|Cookie Authentication| MVC["MVC Controllers"]
    API -->|Public Reads / Admin JWT Writes| REST["API Controllers"]

    MVC --> Services["Dependency Injection - Service Layer"]
    REST --> Services

    Services --> Account["Account & User Services"]
    Services --> Nutrition["Dashboard & Nutrition Services"]
    Services --> Food["Food & Profile Services"]
    Services --> JWT["JWT Token Service"]

    Account --> EF["Entity Framework Core 10"]
    Nutrition --> EF
    Food --> EF

    EF --> SQL[("SQL Server 2022")]
    EF --> SQLite[("SQLite - Local Alternative")]

    Excel["Excel Food Dataset"] --> SSIS["SSIS ETL Pipeline"]
    SSIS --> Staging["Staging & T-SQL Validation"]
    Staging --> SQL
```

Controllers delegate business logic, validation, nutrition calculations and user management to scoped services registered through Dependency Injection.

Entity Framework Core provides data access through a shared database context. SQL Server is the primary database for performance and ETL workflows, while SQLite supports zero-setup local execution.

## Data Model

```mermaid
erDiagram
    USER ||--o{ CONSUMPTION : records
    FOOD ||--o{ CONSUMPTION : references

    USER {
        int Id PK
        string Username UK
        string Password
        string Role
        int DailyCalorieGoal
        double DailyProteinGoal
        double DailyCarbGoal
        double DailyFatGoal
    }

    FOOD {
        int Id PK
        string Name
        int Calories
        double Protein
        double Carbs
        double Fat
    }

    CONSUMPTION {
        int Id PK
        int UserId FK
        int FoodId FK
        datetime Date
        int MealType
        double Amount
    }
```

Passwords are stored as BCrypt hashes. Foreign key constraints maintain referential integrity, and food records referenced by existing consumption entries cannot be deleted.

## SQL Server Performance Optimization

Optimized daily and monthly nutrition queries using a covering index, read-only query execution and selective data projection.

```sql
CREATE INDEX IX_Consumptions_UserId_Date_MealType
ON dbo.Consumptions (UserId, Date, MealType)
INCLUDE (FoodId, Amount);
```

### Database Benchmark

Performance measurements were conducted on SQL Server 2022 Developer using **1,495,040 synthetic consumption records**, representing 256 users across 730 days.

The benchmark used five warm-up requests followed by 40 measured application requests per query.

| Query | Initial Logical Reads | After Optimization | Reduction |
| --- | ---: | ---: | ---: |
| Daily Dashboard | 9,121 | 19 | **99.79%** |
| Monthly Dashboard | 9,601 | 502 | **94.77%** |

The original benchmark was performed with .NET 8 and EF Core 8.

Following the upgrade to .NET 10, EF Core 10 and the service layer refactoring, the same dataset was used to verify database performance again.

| Query | Previous Optimized Reads | Post-Refactoring Reads |
| --- | ---: | ---: |
| Daily Dashboard | 19 | **19** |
| Monthly Dashboard | 502 | **10** |

These measurements represent database-side logical reads rather than end-to-end HTTP latency.

### Database Monitoring & Administration

- Analyzed actual execution plans to identify inefficient query operations.
- Used Query Store and SQL Server Profiler to measure database performance.
- Implemented Extended Events for slow-query monitoring.
- Introduced EF Core Migrations for SQL Server schema management.
- Configured least-privilege database access by separating migration and runtime permissions.

Detailed benchmark results and reproduction steps:

- [Database Performance Report](docs/database-performance-report.md)
- [Post-Refactoring SQL Server Verification](docs/stage-3-sqlserver-verification.md)

## SSIS — ETL & Data Integration

Developed an Excel-to-SQL Server ETL pipeline using SQL Server Integration Services, staging tables and T-SQL validation procedures.

```mermaid
flowchart LR
    A["Excel Dataset"] --> B["SSIS Data Import"]
    B --> C["SQL Server Staging Table"]
    C --> D["Data Validation"]
    D -->|Invalid| E["Rejected Records"]
    D -->|Valid| F["Duplicate Detection"]
    F -->|Duplicate| G["Skipped Records"]
    F -->|Unique| H[("Foods Table")]
```

The pipeline validates source data, supports decimal commas and decimal points, detects duplicate records and prevents repeated imports from creating duplicate food entries.

### ETL Scale Test

| Verification | Result |
| --- | ---: |
| Source Records | 10,000 |
| Successfully Imported | 8,500 |
| Invalid Records Rejected | 1,000 |
| Duplicate Records Skipped | 500 |
| New Records on Repeat Imports | **0** |

The scale test was repeated twice after the initial import, with no additional records inserted.

- [SSIS Package](ssis/FoodImport.dtsx)
- [ETL Documentation](ssis/README.md)
- [Scale Test Dataset Generator](ssis/generate_scale_workbook.py)

## REST API

The Food REST API provides public read access and protected administrative operations.

| Method | Endpoint | Access |
| --- | --- | --- |
| GET | `/api/FoodApi` | Public |
| GET | `/api/FoodApi/{id}` | Public |
| POST | `/api/auth/token` | Valid User Credentials |
| POST | `/api/FoodApi` | Admin JWT |
| DELETE | `/api/FoodApi/{id}` | Admin JWT |

API responses use DTOs and standardized RFC 7807 ProblemDetails for error handling.

Swagger/OpenAPI provides interactive API documentation and Bearer token authentication support.

## Security & Access Control

| Security Mechanism | Implementation |
| --- | --- |
| Web Authentication | Cookie-based authentication |
| API Authentication | Signed JWT Bearer tokens |
| Authorization | Role-Based Access Control with User and Admin roles |
| Password Security | BCrypt password hashing |
| CSRF Protection | ASP.NET Core Antiforgery validation |
| Rate Limiting | Fixed-window limits on authentication endpoints |
| Data Isolation | User-specific consumption records and nutrition goals |
| Input Validation | Server-side validation and standardized API errors |
| Database Security | Least-privilege SQL Server runtime login |

Registration handles concurrent duplicate username requests safely. Administrative API operations require the Admin role, and existing regular users cannot be elevated through initial administrator seeding.

## Testing & Verification

The project includes automated tests for nutrition calculations, authentication, authorization, data validation, database behavior and API contracts.

| Verification | Result |
| --- | --- |
| Automated Test Suite | **106 tests** — 58 unit and 48 integration tests |
| Database Integration | SQL Server 2022 and SQLite |
| Postman / Newman | **16/16 requests and 32/32 assertions passed** |
| Concurrent Registration | Duplicate username handling verified |
| Security Verification | CSRF, RBAC, rate limiting and cross-user isolation |
| Database Verification | EF Core Migrations, covering indexes and referential integrity |

Integration tests use WebApplicationFactory and Testcontainers to verify application behavior against real SQL Server instances and SQLite.

GitHub Actions automates builds, tests and code coverage reporting on pushes and pull requests.

[Postman API Collection](postman/DietCok.postman_collection.json)

## Getting Started

### Prerequisites

- .NET 10 SDK
- Git
- Docker for SQL Server integration tests and optional local SQL Server execution
- SQL Server Integration Services for ETL workflows

### 1. Clone the Repository

```bash
git clone https://github.com/mertugur44/dietcok-aspnet-core-calorie-tracker.git
cd dietcok-aspnet-core-calorie-tracker
```

### 2. Restore Dependencies

```bash
dotnet restore CalorieTracker.sln
```

### 3. Run the Application — SQLite

```bash
dotnet run -- --environment Development
```

SQLite is the default database provider. The application automatically creates the database schema and seeds 12 default food records on first startup.

Development mode ensures that locally configured .NET User Secrets are loaded.

Open:

- Application: [http://localhost:5000](http://localhost:5000)
- Swagger UI: [http://localhost:5000/swagger](http://localhost:5000/swagger)

Existing SQLite databases created before role-based authorization was introduced require a backup and schema upgrade or recreation before use.

### SQL Server Configuration

Configure a reachable SQL Server instance using .NET User Secrets:

```powershell
Read-Host "SQL Server connection string" | ForEach-Object {
    @{ 'ConnectionStrings:SqlServer' = $_ } | ConvertTo-Json | dotnet user-secrets set
}
```

Run the application with SQL Server:

```powershell
dotnet run -- --environment Development --Database:Provider=SqlServer
```

EF Core Migrations are applied automatically in Development mode by default.

For least-privilege runtime access, apply migrations using a privileged account and configure a restricted database login separately.

- [SQL Server Runtime User Script](scripts/sqlserver/create-app-user.sql)
- [Extended Events Monitoring Script](scripts/sqlserver/slow-query-xevents.sql)

### JWT & Administrator Configuration

Configure the JWT signing key and optional initial administrator credentials outside the repository:

```powershell
@{
    'Jwt:SigningKey'     = Read-Host "JWT signing key (32+ chars)"
    'AdminSeed:Username' = Read-Host "Initial admin username"
    'AdminSeed:Password' = Read-Host "Initial admin password (8+ chars)"
} | ConvertTo-Json | dotnet user-secrets set
```

The JWT signing key must be at least 32 bytes. Administrator credentials and signing keys should never be committed to source control.

Restart the application in Development mode after configuring User Secrets.

For SQLite:

```bash
dotnet run -- --environment Development
```

For SQL Server:

```bash
dotnet run -- --environment Development --Database:Provider=SqlServer
```

### Run Automated Tests

With Docker running:

```bash
dotnet test CalorieTracker.sln --configuration Release
```

Testcontainers automatically provisions an isolated SQL Server instance for integration testing.

### Stop the Application

Press `Ctrl+C` in the terminal running the application.

## Project Report

[View the Original Academic Project Report](DIETCOK_ASPNET_FINAL_REPORT.pdf)

## Related Project

DietCok was also implemented using Java and Spring Boot, providing an alternative backend implementation of the nutrition tracking application.

[DietCok — Spring Boot Calorie Tracker](https://github.com/mertugur44/dietcok-spring-boot-calorie-tracker)

## Author

Mert Uğur
