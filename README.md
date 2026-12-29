# DietCok – Calorie and Nutrition Tracker (ASP.NET Core)

**DietCok** is a web application that allows users to track their daily calorie and macronutrient intake, set personal nutrition targets, and monitor their nutritional progress through daily and monthly views.

The application is built with **ASP.NET Core MVC and C#**, using Entity Framework Core for data access, SQLite by default or SQL Server 2022 for persistent storage, and REST APIs for food data retrieval.

## Key Features

- User registration, login, and logout
- Cookie-based authentication and BCrypt password hashing
- Personalized calorie, protein, carbohydrate, and fat targets
- Meal-based food tracking for breakfast, lunch, dinner, and snacks
- Food search and selection
- Automatic calculation of daily calorie and macronutrient intake
- Comparison of nutritional intake against personal targets
- Monthly calendar with color-coded calorie tracking
- Historical nutrition records
- Profile and nutrition target management
- Food entry creation and deletion
- REST API for food data retrieval
- Interactive API documentation with Swagger / OpenAPI
- Configurable SQLite and SQL Server database providers
- Optimized daily and monthly consumption queries
- Excel food import with SSIS, validation and duplicate handling

## Technology Stack

| Area | Technologies |
| --- | --- |
| Backend | C#, .NET 10, ASP.NET Core MVC |
| Data Access | Entity Framework Core 10, LINQ |
| Database | SQLite (default), SQL Server 2022 Developer, T-SQL |
| Local SQL Server | Docker with a persistent data volume |
| Performance analysis | Actual execution plans, Query Store, SQL Server Profiler |
| Data import | SQL Server Integration Services (SSIS), Excel, OLE DB |
| Frontend | Razor Views, HTML, CSS, JavaScript |
| UI Libraries | jQuery, Select2 |
| Authentication | Cookie Authentication |
| Password Security | BCrypt.Net-Next |
| Architecture | MVC, Dependency Injection |
| API | REST API, Swagger / OpenAPI |
| API Testing | Postman |

## System Architecture

The application follows the **Model–View–Controller (MVC)** architectural pattern.

Controllers handle application requests and business logic, Razor Views provide the user interface, and Entity Framework Core manages database operations through `CalorieTrackerContext`.

Dependency Injection is used to provide database context instances to controllers.

```text
User Interface (Razor Views)
             ↓
        Controllers
             ↓
    Entity Framework Core
             ↓
       SQLite or SQL Server
```

## Data Model

The application uses three main entities:

| Entity | Description |
| --- | --- |
| `User` | User account information and daily calorie and macronutrient targets |
| `Food` | Food information and nutritional values |
| `Consumption` | Food consumption records associated with a user and meal |

The data model includes one-to-many relationships between `User` and `Consumption`, and between `Food` and `Consumption`.

## Dashboard and Nutrition Tracking

The dashboard displays daily nutritional intake through a monthly calendar.

For each day, the application calculates:

- Total calories
- Protein intake
- Carbohydrate intake
- Fat intake

Daily nutritional values are compared with the targets defined in the user's profile.

Days below the daily calorie target are displayed in green, while days exceeding the target are displayed in red.

Users can review previous consumption records and update their personal nutrition targets through the profile page.

## SQL Server performance

The daily and monthly dashboards filter consumption records by user and date. A covering index on `(UserId, Date, MealType)` includes `FoodId` and `Amount`. The daily view uses a read-only EF Core query. The monthly view retrieves six fields and preserves the application's existing nutrition calculations.

The benchmark used **1,495,040 synthetic consumption records** for 256 users and 12 foods. Each result is the mean of 40 application requests after five warm-up requests. Query Store measured database execution time, CPU time and logical reads for the consumption query in each request.

| Query | CPU time (ms) | Execution time (ms) | Logical reads | Read reduction |
| --- | ---: | ---: | ---: | ---: |
| Daily | 120.576 → 0.085 | 10.617 → 0.086 | 9,121 → 19 | 99.79% |
| Monthly | 177.467 → 0.380 | 16.410 → 0.381 | 9,601 → 502 | 94.77% |

Database execution time decreased by 99.19% for the daily query and 97.68% for the monthly query. These are database-side measurements, not end-to-end HTTP latency.

Both plans changed from a clustered index scan to an index seek on `Consumptions`. SQL Server Profiler confirmed the application's parameterized queries and the final read counts. The [performance report](docs/database-performance-report.md) includes the actual plans, Query Store measurements and reproduction steps. The [seed script](scripts/performance/seed.sql) regenerates the test data in a dedicated database.

## Excel import with SSIS

The [SSIS package](ssis/FoodImport.dtsx) reads the [sample workbook](ssis/Foods.xlsx) into a SQL Server staging table. T-SQL procedures trim names, convert numeric fields, record invalid rows with reasons and skip duplicate food names. The package accepts decimal commas and decimal points in nutrient fields.

All four package executions succeeded. The first run imported 6 of 16 source rows, rejected 8 and skipped 2 duplicates. Three repeat runs inserted zero new rows. The food table remained at 18 rows, and the food API returned all six imported records with the expected values. See the [SSIS guide](ssis/README.md) for setup, execution and verification.

## REST API

The application provides RESTful endpoints for food data retrieval through `FoodApiController`.

**Swagger / OpenAPI** provides interactive API documentation and request testing. Postman is also used to test API endpoints and responses.

## Security

User sessions are managed through **Cookie Authentication**.

Passwords are hashed using **BCrypt.Net-Next** before being stored in the database.

## Running the Application

### Requirements

- .NET 10 SDK
- Git

Clone the repository:

```bash
git clone https://github.com/mertugur44/dietcok-aspnet-core-calorie-tracker.git
cd dietcok-aspnet-core-calorie-tracker
```

Restore dependencies and start the application:

```bash
dotnet restore
dotnet run
```

SQLite is the default provider. On first startup, `DbInitializer` creates the database and seeds the food list. The SQLite file defaults to `calorietracker.db`.

> **Upgrading from an older SQLite database:** If you have an existing `calorietracker.db` created before user roles were added (missing the `Users.Role` column), the application will refuse to start with an error rather than deleting your file automatically. Back up or remove the old `.db` file and restart the application to recreate it with the current schema.

### API JWT and Admin Seed Configuration

`POST /api/FoodApi` and `DELETE /api/FoodApi/{id}` require an `Admin` Bearer JWT issued by `POST /api/auth/token`. Store the signing key (at least 32 bytes) and optional initial admin credentials outside the repository using .NET User Secrets (in Development) or environment variables (`Jwt__SigningKey`, `AdminSeed__Username`, `AdminSeed__Password`):

```powershell
@{
    'Jwt:SigningKey'     = Read-Host "JWT signing key (32+ chars)"
    'AdminSeed:Username' = Read-Host "Initial admin username"
    'AdminSeed:Password' = Read-Host "Initial admin password (8+ chars)"
} | ConvertTo-Json | dotnet user-secrets set
```

If `AdminSeed:Username` already belongs to a non-admin account, startup stops with an error and will never elevate that user to `Admin`.

### SQL Server development

Use a dedicated SQL Server database. The development login needs permission to create the schema on first startup. Store the connection string outside the repository using .NET User Secrets. In PowerShell, enter the connection string at the prompt to keep it out of shell history.

```powershell
Read-Host "SQL Server connection string" | ForEach-Object {
    @{ 'ConnectionStrings:SqlServer' = $_ } | ConvertTo-Json | dotnet user-secrets set
}
```

Use the host port published by your Docker container and the name of the database you created. For local development, use encryption and trust the local server certificate when required.

Run with SQL Server in Development mode. The command-line setting applies to this run only.

```powershell
dotnet run -- --environment Development --Database:Provider=SqlServer
```

For other environments, supply `ConnectionStrings__SqlServer` through the environment. Each provider stores its own data. Switching providers does not transfer records.

For an existing SQL Server database, run the [consumption index script](scripts/sqlserver/consumption-index.sql) in that database. See the [performance report](docs/database-performance-report.md) for the benchmark data, execution plans and Query Store results.

The [SSIS food import guide](ssis/README.md) covers Excel ingestion, validation, duplicate handling and verification in a separate SQL Server database.

Swagger documentation is available at the `/swagger` route while the application is running.

## Verification

The final build completed with zero errors and zero warnings. Both database providers passed 16 HTTP regression checks covering authentication, profile updates, food API operations, consumption tracking, nutrition totals and persistence across restarts. SQLite also passed its integrity check on an existing database and a clean installation.

The integration test suite covers authentication, profile updates, food API operations, consumption tracking, daily and monthly totals, decimal separator handling (`1.1` and `1,1`), and SQLite startup. With Docker running (used by Testcontainers for SQL Server), run:

```bash
dotnet test
```

## Repository Structure

```text
docs/                  Performance report and actual execution plans
scripts/               Benchmark and SQL Server index scripts
ssis/                  SSIS package, sample Excel workbook and SQL scripts
Controllers/
├── AccountController.cs
├── DashboardController.cs
├── ProfileController.cs
└── Api/
    └── FoodApiController.cs

Data/
├── CalorieTrackerContext.cs
└── DbInitializer.cs

Models/
├── AccountViewModels.cs
├── Consumption.cs
├── Food.cs
└── User.cs

Views/
├── Account/
├── Dashboard/
├── Profile/
└── Shared/

wwwroot/
├── css/
└── img/
```

## Project Report

The project report contains detailed information about the system architecture, technologies, UML class diagram, application interfaces, and development process.

[View the Full Project Report](./DIETCOK_ASPNET_FINAL_REPORT.pdf)

## Related Project

DietCok also has a Java and Spring Boot implementation focused on software testing, quality assurance, and automated test execution.

[DietCok – Spring Boot Calorie Tracker](https://github.com/mertugur44/dietcok-spring-boot-calorie-tracker)
