using CalorieTracker.Models;
using CalorieTracker.Services;

namespace CalorieTracker.UnitTests;

public sealed class InputValidatorTests
{
    [Theory]
    [InlineData(1900, 1, true)]
    [InlineData(2025, 12, true)]
    [InlineData(2100, 6, true)]
    [InlineData(1899, 12, false)]
    [InlineData(2101, 1, false)]
    [InlineData(2025, 0, false)]
    [InlineData(2025, 13, false)]
    [InlineData(-1, 5, false)]
    public void IsValidYearMonth_BoundaryValues_ValidateAsExpected(int year, int month, bool expected)
    {
        Assert.Equal(expected, InputValidator.IsValidYearMonth(year, month));
    }

    [Theory]
    [InlineData(MealType.BREAKFAST, true)]
    [InlineData(MealType.LUNCH, true)]
    [InlineData(MealType.DINNER, true)]
    [InlineData(MealType.SNACK, true)]
    [InlineData((MealType)(-1), false)]
    [InlineData((MealType)4, false)]
    [InlineData((MealType)999, false)]
    public void IsValidMealType_BoundaryValues_ValidateAsExpected(MealType mealType, bool expected)
    {
        Assert.Equal(expected, InputValidator.IsValidMealType(mealType));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("1234567", false)]
    [InlineData("12345678", true)]
    public void IsValidPassword_EnforcesMinimumLengthOf8(string? password, bool expected)
    {
        Assert.Equal(expected, InputValidator.IsValidPassword(password));
    }

    [Fact]
    public void IsValidPassword_EnforcesMaximumLengthOf100()
    {
        Assert.True(InputValidator.IsValidPassword(new string('a', 100)));
        Assert.False(InputValidator.IsValidPassword(new string('a', 101)));
    }

    [Theory]
    [InlineData(500, null, null, null, true)]
    [InlineData(10000, 0, 0, 0, true)]
    [InlineData(2000, 2000, 2000, 2000, true)]
    [InlineData(499, null, null, null, false)]
    [InlineData(10001, null, null, null, false)]
    [InlineData(2000, -1, null, null, false)]
    [InlineData(2000, 2001, null, null, false)]
    [InlineData(2000, null, -1, null, false)]
    [InlineData(2000, null, 2001, null, false)]
    [InlineData(2000, null, null, -1, false)]
    [InlineData(2000, null, null, 2001, false)]
    public void ValidateGoals_BoundaryValues_ValidateAsExpected(
        int calories,
        int? protein,
        int? carbs,
        int? fat,
        bool expectedValid)
    {
        var error = InputValidator.ValidateGoals(calories, protein, carbs, fat);
        Assert.Equal(expectedValid, error == null);
    }

    [Theory]
    [InlineData("Elma", 0, null, null, null, true)]
    [InlineData("Biftek", 10000, 1000.0, 1000.0, 1000.0, true)]
    [InlineData("", 100, null, null, null, false)]
    [InlineData("   ", 100, null, null, null, false)]
    [InlineData("Elma", -1, null, null, null, false)]
    [InlineData("Elma", 10001, null, null, null, false)]
    [InlineData("Elma", 100, -0.1, null, null, false)]
    [InlineData("Elma", 100, 1000.1, null, null, false)]
    [InlineData("Elma", 100, null, -1.0, null, false)]
    [InlineData("Elma", 100, null, null, 1001.0, false)]
    public void ValidateFoodValues_BoundaryValues_ValidateAsExpected(
        string? name,
        int calories,
        double? protein,
        double? carbs,
        double? fat,
        bool expectedValid)
    {
        var error = InputValidator.ValidateFoodValues(name, calories, protein, carbs, fat);
        Assert.Equal(expectedValid, error == null);
    }
}
