using CalorieTracker.Data;
using CalorieTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace CalorieTracker.Services;

public enum FoodDeleteStatus
{
    Deleted,
    NotFound,
    InUse
}

public interface IFoodService
{
    Task<List<FoodResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<FoodResponse?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<FoodResponse> CreateAsync(CreateFoodRequest request, CancellationToken cancellationToken = default);
    Task<FoodDeleteStatus> DeleteAsync(long id, CancellationToken cancellationToken = default);
}

public sealed class FoodService : IFoodService
{
    private readonly CalorieTrackerContext _context;

    public FoodService(CalorieTrackerContext context)
    {
        _context = context;
    }

    public Task<List<FoodResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return _context.Foods
            .AsNoTracking()
            .Select(f => new FoodResponse(f.Id, f.Name, f.Calories, f.Protein, f.Carbs, f.Fat))
            .ToListAsync(cancellationToken);
    }

    public Task<FoodResponse?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return _context.Foods
            .AsNoTracking()
            .Where(f => f.Id == id)
            .Select(f => new FoodResponse(f.Id, f.Name, f.Calories, f.Protein, f.Carbs, f.Fat))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<FoodResponse> CreateAsync(CreateFoodRequest request, CancellationToken cancellationToken = default)
    {
        var food = new Food
        {
            Name = request.Name.Trim(),
            Calories = request.Calories,
            Protein = request.Protein,
            Carbs = request.Carbs,
            Fat = request.Fat
        };

        _context.Foods.Add(food);
        await _context.SaveChangesAsync(cancellationToken);

        return new FoodResponse(food.Id, food.Name, food.Calories, food.Protein, food.Carbs, food.Fat);
    }

    public async Task<FoodDeleteStatus> DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        var food = await _context.Foods.FindAsync([id], cancellationToken);
        if (food == null)
        {
            return FoodDeleteStatus.NotFound;
        }

        var isReferenced = await _context.Consumptions.AnyAsync(c => c.FoodId == id, cancellationToken);
        if (isReferenced)
        {
            return FoodDeleteStatus.InUse;
        }

        _context.Foods.Remove(food);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return FoodDeleteStatus.Deleted;
        }
        catch (DbUpdateException)
        {
            return FoodDeleteStatus.InUse;
        }
    }
}
