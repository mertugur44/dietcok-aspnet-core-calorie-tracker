using System.Globalization;

namespace CalorieTracker.Services;

public static class NutritionCalculator
{
    public static bool TryParseAmount(string? rawAmount, out double quantity)
    {
        // Both separators represent decimals here. Never interpret either as a thousands separator.
        if (!double.TryParse(
                rawAmount?.Replace(',', '.'),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out quantity))
        {
            quantity = 0;
            return false;
        }

        return double.IsFinite(quantity)
               && quantity > 0
               && quantity <= InputValidator.MaxConsumptionAmount;
    }

    public static int CalculateCalories(int caloriesPer100g, double amount)
        => (int)Math.Round(caloriesPer100g * amount, MidpointRounding.AwayFromZero);

    public static double CalculateMacro(double? macroPer100g, double amount)
        => (macroPer100g ?? 0.0) * amount;
}
