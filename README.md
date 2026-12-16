# DietCok – Calorie and Nutrition Tracker (ASP.NET Core)

**DietCok** is a web application that allows users to track their daily calorie and macronutrient intake, set personal nutrition targets, and monitor their nutritional progress through daily and monthly views.

The application is built with **ASP.NET Core MVC and C#**, using Entity Framework Core for data access, SQLite for persistent storage, and REST APIs for food data retrieval.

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

## Technology Stack

| Area | Technologies |
| --- | --- |
| Backend | C#, .NET 8, ASP.NET Core MVC |
| Data Access | Entity Framework Core 8, LINQ |
| Database | SQLite |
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
       SQLite Database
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

## REST API

The application provides RESTful endpoints for food data retrieval through `FoodApiController`.

**Swagger / OpenAPI** provides interactive API documentation and request testing. Postman is also used to test API endpoints and responses.

## Security

User sessions are managed through **Cookie Authentication**.

Passwords are hashed using **BCrypt.Net-Next** before being stored in the database.

## Running the Application

### Requirements

- .NET 8 SDK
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

On the first startup, the SQLite database is created and initial data is populated through `DbInitializer`.

Swagger documentation is available at the `/swagger` route while the application is running.

## Repository Structure

```text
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
