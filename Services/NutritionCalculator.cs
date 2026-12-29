using System.Globalization;

namespace CalorieTracker.Services;

public static class NutritionCalculator
{
    public static bool TryParseAmount(string? rawAmount, out double quantity)
    {
        // Both separators represent decimals here. Never interpret either as a thousands separator.
        return double.TryParse(
                   rawAmount?.Replace(',', '.'),
                   NumberStyles.Float,
                   CultureInfo.InvariantCulture,
                   out quantity)
               && double.IsFinite(quantity);
    }

    public static int CalculateDailyItemCalories(int caloriesPer100g, double amount)
        => (int)(caloriesPer100g * amount);

    public static int CalculateMealItemCalories(int caloriesPer100g, double amount)
        => (int)Math.Round(caloriesPer100g * amount);

    public static double CalculateMacro(double? macroPer100g, double amount)
        => (macroPer100g ?? 0.0) * amount;
}
