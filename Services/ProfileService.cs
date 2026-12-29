using CalorieTracker.Data;
using Microsoft.EntityFrameworkCore;

namespace CalorieTracker.Services;

public interface IProfileService
{
    Task<bool> UpdateGoalsAsync(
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

    public async Task<bool> UpdateGoalsAsync(
        long userId,
        int dailyCalorieGoal,
        int? dailyProteinGoal,
        int? dailyCarbGoal,
        int? dailyFatGoal,
        CancellationToken cancellationToken = default)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user == null)
        {
            return false;
        }

        user.DailyCalorieGoal = dailyCalorieGoal;
        user.DailyProteinGoal = dailyProteinGoal;
        user.DailyCarbGoal = dailyCarbGoal;
        user.DailyFatGoal = dailyFatGoal;

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
