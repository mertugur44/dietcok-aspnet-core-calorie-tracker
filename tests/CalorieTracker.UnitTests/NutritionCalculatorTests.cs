using CalorieTracker.Services;

namespace CalorieTracker.UnitTests;

public sealed class NutritionCalculatorTests
{
    [Theory]
    [InlineData("1.1", 1.1)]
    [InlineData("1,1", 1.1)]
    [InlineData("0.01", 0.01)]
    [InlineData("1000", 1000.0)]
    [InlineData(" 2.5 ", 2.5)]
    public void TryParseAmount_ValidValues_ReturnsTrue(string raw, double expected)
    {
        var ok = NutritionCalculator.TryParseAmount(raw, out var quantity);

        Assert.True(ok);
        Assert.Equal(expected, quantity, precision: 6);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("0")]
    [InlineData("-0.01")]
    [InlineData("-5")]
    [InlineData("1000.01")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-Infinity")]
    [InlineData("abc")]
    [InlineData("1.2.3")]
    public void TryParseAmount_InvalidOrOutOfRangeValues_ReturnsFalse(string? raw)
    {
        var ok = NutritionCalculator.TryParseAmount(raw, out _);

        Assert.False(ok);
    }

    [Theory]
    [InlineData(89, 1.1, 98)]     // 97.9 -> 98 (previously inconsistent 97 vs 98)
    [InlineData(51, 0.5, 26)]     // 25.5 -> 26 (midpoint away from zero)
    [InlineData(52, 0.5, 26)]     // 26.0 -> 26
    [InlineData(100, 0.254, 25)]  // 25.4 -> 25
    [InlineData(100, 0.255, 26)]  // 25.5 -> 26
    [InlineData(0, 2.0, 0)]
    public void CalculateCalories_UsesUniformAwayFromZeroRounding(int caloriesPer100g, double amount, int expected)
    {
        var result = NutritionCalculator.CalculateCalories(caloriesPer100g, amount);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(null, 1.5, 0.0)]
    [InlineData(1.1, 1.1, 1.21)]
    [InlineData(22.8, 1.1, 25.08)]
    [InlineData(0.0, 3.0, 0.0)]
    public void CalculateMacro_HandlesNullAndMultipliesCorrectly(double? macroPer100g, double amount, double expected)
    {
        var result = NutritionCalculator.CalculateMacro(macroPer100g, amount);

        Assert.Equal(expected, result, precision: 6);
    }
}
