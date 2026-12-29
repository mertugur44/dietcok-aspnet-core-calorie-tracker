using CalorieTracker.Data;
using CalorieTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace CalorieTracker.Services;

public interface IFoodService
{
    Task<List<Food>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Food?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<Food> CreateAsync(Food food, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default);
}

public sealed class FoodService : IFoodService
{
    private readonly CalorieTrackerContext _context;

    public FoodService(CalorieTrackerContext context)
    {
        _context = context;
    }

    public Task<List<Food>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return _context.Foods
            .AsNoTracking()
            .Select(f => new Food
            {
                Id = f.Id,
                Name = f.Name,
                Calories = f.Calories,
                Protein = f.Protein,
                Carbs = f.Carbs,
                Fat = f.Fat
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<Food?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.Foods
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
    }

    public async Task<Food> CreateAsync(Food food, CancellationToken cancellationToken = default)
    {
        _context.Foods.Add(food);
        await _context.SaveChangesAsync(cancellationToken);
        return food;
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        var food = await _context.Foods.FindAsync([id], cancellationToken);
        if (food == null)
        {
            return false;
        }

        _context.Foods.Remove(food);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
