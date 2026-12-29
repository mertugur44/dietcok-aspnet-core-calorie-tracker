using CalorieTracker.Models;

namespace CalorieTracker.Services;

public static class InputValidator
{
    public const int MinPasswordLength = 8;
    public const int MinCalorieGoal = 500;
    public const int MaxCalorieGoal = 10000;
    public const int MinMacroGoal = 0;
    public const int MaxMacroGoal = 2000;
    public const double MaxConsumptionAmount = 1000.0;
    public const int MinYear = 1900;
    public const int MaxYear = 2100;

    public static bool IsValidYearMonth(int year, int month)
        => year is >= MinYear and <= MaxYear && month is >= 1 and <= 12;

    public static bool IsValidMealType(MealType mealType)
        => Enum.IsDefined(mealType);

    public static bool IsValidPassword(string? password)
        => !string.IsNullOrEmpty(password) && password.Length >= MinPasswordLength && password.Length <= 100;

    public static string? ValidateGoals(
        int dailyCalorieGoal,
        int? dailyProteinGoal,
        int? dailyCarbGoal,
        int? dailyFatGoal)
    {
        if (dailyCalorieGoal < MinCalorieGoal || dailyCalorieGoal > MaxCalorieGoal)
        {
            return $"Günlük kalori hedefi {MinCalorieGoal} ile {MaxCalorieGoal} arasında olmalıdır.";
        }

        if (dailyProteinGoal is < MinMacroGoal or > MaxMacroGoal)
        {
            return $"Günlük protein hedefi {MinMacroGoal} ile {MaxMacroGoal} arasında olmalıdır.";
        }

        if (dailyCarbGoal is < MinMacroGoal or > MaxMacroGoal)
        {
            return $"Günlük karbonhidrat hedefi {MinMacroGoal} ile {MaxMacroGoal} arasında olmalıdır.";
        }

        if (dailyFatGoal is < MinMacroGoal or > MaxMacroGoal)
        {
            return $"Günlük yağ hedefi {MinMacroGoal} ile {MaxMacroGoal} arasında olmalıdır.";
        }

        return null;
    }

    public static string? ValidateFoodValues(string? name, int calories, double? protein, double? carbs, double? fat)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > 200)
        {
            return "Besin adı 1 ile 200 karakter arasında olmalıdır.";
        }

        if (calories is < 0 or > 10000)
        {
            return "Kalori değeri 0 ile 10000 arasında olmalıdır.";
        }

        if (protein is < 0 or > 1000 || (protein.HasValue && !double.IsFinite(protein.Value)))
        {
            return "Protein değeri 0 ile 1000 arasında olmalıdır.";
        }

        if (carbs is < 0 or > 1000 || (carbs.HasValue && !double.IsFinite(carbs.Value)))
        {
            return "Karbonhidrat değeri 0 ile 1000 arasında olmalıdır.";
        }

        if (fat is < 0 or > 1000 || (fat.HasValue && !double.IsFinite(fat.Value)))
        {
            return "Yağ değeri 0 ile 1000 arasında olmalıdır.";
        }

        return null;
    }
}
