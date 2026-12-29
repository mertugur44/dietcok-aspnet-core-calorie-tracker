namespace CalorieTracker.Models;

public sealed class CalendarDay
{
    public int Day { get; set; }
    public DateOnly Date { get; set; }
    public string Status { get; set; } // 'no-data', 'over-limit', 'under-limit'
    public int? TotalCalories { get; set; }
    public double Protein { get; set; }
    public double Carbs { get; set; }
    public double Fat { get; set; }

    public CalendarDay(int day, DateOnly date, string status, int? totalCalories, double protein, double carbs, double fat)
    {
        Day = day;
        Date = date;
        Status = status;
        TotalCalories = totalCalories;
        Protein = protein;
        Carbs = carbs;
        Fat = fat;
    }
}
