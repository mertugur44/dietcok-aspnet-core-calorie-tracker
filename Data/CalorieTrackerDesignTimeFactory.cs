using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CalorieTracker.Data
{
    public sealed class CalorieTrackerDesignTimeFactory : IDesignTimeDbContextFactory<CalorieTrackerContext>
    {
        public CalorieTrackerContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<CalorieTrackerContext>();
            var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__SqlServer");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                optionsBuilder.UseSqlServer();
            }
            else
            {
                optionsBuilder.UseSqlServer(connectionString);
            }

            return new CalorieTrackerContext(optionsBuilder.Options);
        }
    }
}
