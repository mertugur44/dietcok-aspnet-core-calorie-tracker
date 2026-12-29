using System.Data;
using CalorieTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace CalorieTracker.Data
{
    public static class DbInitializer
    {
        public static void Initialize(CalorieTrackerContext context, IConfiguration? configuration = null)
        {
            var runMigrationsOnStartup = !string.Equals(
                configuration?["Database:RunMigrationsOnStartup"],
                "false",
                StringComparison.OrdinalIgnoreCase);

            if (context.Database.IsSqlServer())
            {
                if (runMigrationsOnStartup)
                {
                    context.Database.Migrate();
                }
            }
            else
            {
                context.Database.EnsureCreated();
                EnsureSqliteSchemaIsCurrent(context);
            }

            SeedFoods(context);
            SeedAdminUser(context, configuration);
        }

        private static void EnsureSqliteSchemaIsCurrent(CalorieTrackerContext context)
        {
            var connection = context.Database.GetDbConnection();
            var shouldClose = connection.State != ConnectionState.Open;
            if (shouldClose)
            {
                connection.Open();
            }

            try
            {
                using var command = connection.CreateCommand();
                command.CommandText = "PRAGMA table_info('Users');";

                var hasUsersTable = false;
                var hasRoleColumn = false;

                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    hasUsersTable = true;
                    var columnName = reader.GetString(1);
                    if (string.Equals(columnName, nameof(User.Role), StringComparison.OrdinalIgnoreCase))
                    {
                        hasRoleColumn = true;
                        break;
                    }
                }

                if (hasUsersTable && !hasRoleColumn)
                {
                    throw new InvalidOperationException(
                        "The existing SQLite database schema is outdated (missing 'Users.Role' column). " +
                        "Back up or delete the old SQLite .db file (default: calorietracker.db) and restart the application to recreate it.");
                }
            }
            finally
            {
                if (shouldClose)
                {
                    connection.Close();
                }
            }
        }

        private static void SeedFoods(CalorieTrackerContext context)
        {
            if (context.Foods.Any())
            {
                return;
            }

            var foods = new Food[]
            {
                new Food { Name = "Muz (100g)", Calories = 89, Protein = 1.1, Carbs = 22.8, Fat = 0.3 },
                new Food { Name = "Elma (100g)", Calories = 52, Protein = 0.3, Carbs = 13.8, Fat = 0.2 },
                new Food { Name = "Tavuk Göğsü (100g)", Calories = 165, Protein = 31.0, Carbs = 0.0, Fat = 3.6 },
                new Food { Name = "Beyaz Pirinç Pilavı (100g)", Calories = 130, Protein = 2.7, Carbs = 28.0, Fat = 0.3 },
                new Food { Name = "Haşlanmış Yumurta (Adet - 50g)", Calories = 78, Protein = 6.3, Carbs = 0.6, Fat = 5.3 },
                new Food { Name = "Yulaf Ezmesi (100g)", Calories = 389, Protein = 16.9, Carbs = 66.3, Fat = 6.9 },
                new Food { Name = "Tam Yağlı Süt (100ml)", Calories = 61, Protein = 3.2, Carbs = 4.8, Fat = 3.3 },
                new Food { Name = "Tam Buğday Ekmeği (Dilim - 30g)", Calories = 74, Protein = 3.9, Carbs = 12.3, Fat = 1.0 },
                new Food { Name = "Zeytinyağı (Yemek Kaşığı - 10ml)", Calories = 88, Protein = 0.0, Carbs = 0.0, Fat = 10.0 },
                new Food { Name = "Dana Biftek (100g)", Calories = 250, Protein = 26.0, Carbs = 0.0, Fat = 15.0 },
                new Food { Name = "Fıstık Ezmesi (Yemek Kaşığı - 15g)", Calories = 90, Protein = 3.8, Carbs = 3.0, Fat = 7.5 },
                new Food { Name = "Süzme Yoğurt (100g)", Calories = 97, Protein = 9.0, Carbs = 4.0, Fat = 5.0 }
            };

            context.Foods.AddRange(foods);
            context.SaveChanges();
        }

        private static void SeedAdminUser(CalorieTrackerContext context, IConfiguration? configuration)
        {
            if (configuration == null)
            {
                return;
            }

            var adminUsername = configuration["AdminSeed:Username"]?.Trim();
            var adminPassword = configuration["AdminSeed:Password"];

            if (string.IsNullOrWhiteSpace(adminUsername) || string.IsNullOrWhiteSpace(adminPassword))
            {
                return;
            }

            var existing = context.Users.FirstOrDefault(u => u.Username == adminUsername);
            if (existing == null)
            {
                context.Users.Add(new User
                {
                    Username = adminUsername,
                    Password = BCrypt.Net.BCrypt.HashPassword(adminPassword),
                    Role = UserRoles.Admin,
                    DailyCalorieGoal = 2000
                });
                context.SaveChanges();
                return;
            }

            if (!string.Equals(existing.Role, UserRoles.Admin, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"AdminSeed:Username ('{adminUsername}') already exists as a non-admin user. " +
                    "Refusing to elevate an existing user account to Admin. Configure a different AdminSeed:Username.");
            }
        }
    }
}
