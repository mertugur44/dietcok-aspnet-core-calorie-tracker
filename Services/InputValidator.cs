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
}
