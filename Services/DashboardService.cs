using System.Globalization;
using CalorieTracker.Data;
using CalorieTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace CalorieTracker.Services;

public sealed record MonthlyDashboardResult(
    string MonthNameTr,
    int Year,
    List<List<CalendarDay?>> Weeks,
    int PrevMonth,
    int PrevYear,
    int NextMonth,
    int NextYear);

public sealed record DailyViewResult(
    string Date,
    Dictionary<MealType, List<Consumption>> GroupedConsumptions,
    Dictionary<MealType, int> MealTotals,
    int TotalCalories,
    string TotalProtein,
    string TotalCarbs,
    string TotalFat,
    bool IsOverLimit,
    List<Food> Foods,
    int UserGoal);

public enum AddConsumptionStatus
{
    Success,
    InvalidDate,
    InvalidMealType,
    FoodNotFound,
    InvalidAmount
}

public interface IDashboardService
{
    Task<MonthlyDashboardResult?> GetMonthlyDashboardAsync(User user, int? year, int? month, CancellationToken cancellationToken = default);
    Task<DailyViewResult> GetDailyViewAsync(User user, DateOnly localDate, CancellationToken cancellationToken = default);
    Task<AddConsumptionStatus> AddConsumptionAsync(long userId, string date, long foodId, MealType mealType, string? amount, CancellationToken cancellationToken = default);
    Task<bool> DeleteConsumptionAsync(long userId, long consumptionId, CancellationToken cancellationToken = default);
}

public sealed class DashboardService : IDashboardService
{
    private readonly CalorieTrackerContext _context;

    public DashboardService(CalorieTrackerContext context)
    {
        _context = context;
    }

    public async Task<MonthlyDashboardResult?> GetMonthlyDashboardAsync(
        User user,
        int? year,
        int? month,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.Now;
        int targetYear = year ?? now.Year;
        int targetMonth = month ?? now.Month;

        if (!InputValidator.IsValidYearMonth(targetYear, targetMonth))
        {
            return null;
        }

        var startDate = new DateOnly(targetYear, targetMonth, 1);
        var endDate = startDate.AddMonths(1).AddDays(-1);

        // Preserve six-column projection aligned with covering index (UserId, Date, MealType) INCLUDE (FoodId, Amount).
        var monthlyConsumptions = await _context.Consumptions
            .AsNoTracking()
            .Where(c => c.UserId == user.Id && c.Date >= startDate && c.Date <= endDate)
            .Select(c => new
            {
                c.Date,
                c.Amount,
                c.Food.Calories,
                c.Food.Protein,
                c.Food.Carbs,
                c.Food.Fat
            })
            .ToListAsync(cancellationToken);

        var monthlyStats = monthlyConsumptions
            .GroupBy(c => c.Date)
            .ToDictionary(
                g => g.Key,
                g => new
                {
                    Calories = g.Sum(c => NutritionCalculator.CalculateCalories(c.Calories, c.Amount)),
                    Protein = g.Sum(c => NutritionCalculator.CalculateMacro(c.Protein, c.Amount)),
                    Carbs = g.Sum(c => NutritionCalculator.CalculateMacro(c.Carbs, c.Amount)),
                    Fat = g.Sum(c => NutritionCalculator.CalculateMacro(c.Fat, c.Amount))
                });

        var weeks = new List<List<CalendarDay?>>();
        var currentWeek = new List<CalendarDay?>();

        int firstDayVal = (int)startDate.DayOfWeek;
        int padding = (firstDayVal + 6) % 7; // Monday start padding

        for (int i = 0; i < padding; i++)
        {
            currentWeek.Add(null);
        }

        int daysInMonth = DateTime.DaysInMonth(targetYear, targetMonth);
        for (int day = 1; day <= daysInMonth; day++)
        {
            var date = new DateOnly(targetYear, targetMonth, day);
            string status = "no-data";
            int? total = null;
            double protein = 0.0, carbs = 0.0, fat = 0.0;

            if (monthlyStats.TryGetValue(date, out var stats))
            {
                total = stats.Calories;
                protein = stats.Protein;
                carbs = stats.Carbs;
                fat = stats.Fat;
                status = total > user.DailyCalorieGoal ? "over-limit" : "under-limit";
            }

            currentWeek.Add(new CalendarDay(day, date, status, total, protein, carbs, fat));

            if (currentWeek.Count == 7)
            {
                weeks.Add(currentWeek);
                currentWeek = new List<CalendarDay?>();
            }
        }

        if (currentWeek.Count > 0)
        {
            while (currentWeek.Count < 7)
            {
                currentWeek.Add(null);
            }
            weeks.Add(currentWeek);
        }

        var trLocale = new CultureInfo("tr-TR");
        string monthNameTr = startDate.ToString("MMMM", trLocale).ToUpper(trLocale);

        int prevMonth = targetMonth == 1 ? 12 : targetMonth - 1;
        int prevYear = targetMonth == 1 ? targetYear - 1 : targetYear;
        int nextMonth = targetMonth == 12 ? 1 : targetMonth + 1;
        int nextYear = targetMonth == 12 ? targetYear + 1 : targetYear;

        return new MonthlyDashboardResult(monthNameTr, targetYear, weeks, prevMonth, prevYear, nextMonth, nextYear);
    }

    public async Task<DailyViewResult> GetDailyViewAsync(
        User user,
        DateOnly localDate,
        CancellationToken cancellationToken = default)
    {
        // Preserve read-only ordered query aligned with covering index (UserId, Date, MealType) INCLUDE (FoodId, Amount).
        var consumptions = await _context.Consumptions
            .AsNoTracking()
            .Include(c => c.Food)
            .Where(c => c.UserId == user.Id && c.Date == localDate)
            .OrderBy(c => c.MealType)
            .ToListAsync(cancellationToken);

        var groupedConsumptions = new Dictionary<MealType, List<Consumption>>
        {
            { MealType.BREAKFAST, new List<Consumption>() },
            { MealType.LUNCH, new List<Consumption>() },
            { MealType.DINNER, new List<Consumption>() },
            { MealType.SNACK, new List<Consumption>() }
        };

        foreach (var c in consumptions)
        {
            groupedConsumptions[c.MealType].Add(c);
        }

        var mealTotals = new Dictionary<MealType, int>();
        foreach (var kvp in groupedConsumptions)
        {
            int sum = kvp.Value.Sum(c => NutritionCalculator.CalculateCalories(c.Food.Calories, c.Amount));
            mealTotals[kvp.Key] = sum;
        }

        int totalCalories = mealTotals.Values.Sum();
        bool isOverLimit = totalCalories > user.DailyCalorieGoal;

        double totalProtein = consumptions.Sum(c => NutritionCalculator.CalculateMacro(c.Food.Protein, c.Amount));
        double totalCarbs = consumptions.Sum(c => NutritionCalculator.CalculateMacro(c.Food.Carbs, c.Amount));
        double totalFat = consumptions.Sum(c => NutritionCalculator.CalculateMacro(c.Food.Fat, c.Amount));

        var foods = await _context.Foods.AsNoTracking().OrderBy(f => f.Name).ToListAsync(cancellationToken);

        return new DailyViewResult(
            localDate.ToString("yyyy-MM-dd"),
            groupedConsumptions,
            mealTotals,
            totalCalories,
            totalProtein.ToString("F1", CultureInfo.InvariantCulture),
            totalCarbs.ToString("F1", CultureInfo.InvariantCulture),
            totalFat.ToString("F1", CultureInfo.InvariantCulture),
            isOverLimit,
            foods,
            user.DailyCalorieGoal);
    }

    public async Task<AddConsumptionStatus> AddConsumptionAsync(
        long userId,
        string date,
        long foodId,
        MealType mealType,
        string? amount,
        CancellationToken cancellationToken = default)
    {
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", out var localDate))
        {
            return AddConsumptionStatus.InvalidDate;
        }

        if (!InputValidator.IsValidMealType(mealType))
        {
            return AddConsumptionStatus.InvalidMealType;
        }

        var foodExists = await _context.Foods.AnyAsync(f => f.Id == foodId, cancellationToken);
        if (!foodExists)
        {
            return AddConsumptionStatus.FoodNotFound;
        }

        if (!NutritionCalculator.TryParseAmount(amount, out var quantity))
        {
            return AddConsumptionStatus.InvalidAmount;
        }

        var consumption = new Consumption
        {
            UserId = userId,
            FoodId = foodId,
            Date = localDate,
            MealType = mealType,
            Amount = quantity
        };

        _context.Consumptions.Add(consumption);
        await _context.SaveChangesAsync(cancellationToken);
        return AddConsumptionStatus.Success;
    }

    public async Task<bool> DeleteConsumptionAsync(
        long userId,
        long consumptionId,
        CancellationToken cancellationToken = default)
    {
        var consumption = await _context.Consumptions.FindAsync([consumptionId], cancellationToken);
        if (consumption == null || consumption.UserId != userId)
        {
            return false;
        }

        _context.Consumptions.Remove(consumption);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
