using CalorieTracker.Data;
using Microsoft.EntityFrameworkCore;

namespace CalorieTracker.Services;

public sealed record GoalUpdateResult(bool Succeeded, bool UserNotFound = false, string? ErrorMessage = null);

public interface IProfileService
{
    Task<GoalUpdateResult> UpdateGoalsAsync(
        long userId,
        int dailyCalorieGoal,
        int? dailyProteinGoal,
        int? dailyCarbGoal,
        int? dailyFatGoal,
        CancellationToken cancellationToken = default);
}

public sealed class ProfileService : IProfileService
{
    private readonly CalorieTrackerContext _context;

    public ProfileService(CalorieTrackerContext context)
    {
        _context = context;
    }

    public async Task<GoalUpdateResult> UpdateGoalsAsync(
        long userId,
        int dailyCalorieGoal,
        int? dailyProteinGoal,
        int? dailyCarbGoal,
        int? dailyFatGoal,
        CancellationToken cancellationToken = default)
    {
        var validationError = InputValidator.ValidateGoals(
            dailyCalorieGoal,
            dailyProteinGoal,
            dailyCarbGoal,
            dailyFatGoal);

        if (validationError != null)
        {
            return new GoalUpdateResult(false, ErrorMessage: validationError);
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user == null)
        {
            return new GoalUpdateResult(false, UserNotFound: true);
        }

        user.DailyCalorieGoal = dailyCalorieGoal;
        user.DailyProteinGoal = dailyProteinGoal;
        user.DailyCarbGoal = dailyCarbGoal;
        user.DailyFatGoal = dailyFatGoal;

        await _context.SaveChangesAsync(cancellationToken);
        return new GoalUpdateResult(true);
    }
}
