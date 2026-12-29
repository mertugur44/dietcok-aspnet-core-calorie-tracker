using System.Security.Claims;
using CalorieTracker.Data;
using CalorieTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace CalorieTracker.Services;

public interface ICurrentUserService
{
    Task<User?> GetCurrentUserAsync(ClaimsPrincipal principal, bool trackChanges = false, CancellationToken cancellationToken = default);
}

public sealed class CurrentUserService : ICurrentUserService
{
    private readonly CalorieTrackerContext _context;

    public CurrentUserService(CalorieTrackerContext context)
    {
        _context = context;
    }

    public async Task<User?> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        bool trackChanges = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<User> query = trackChanges ? _context.Users : _context.Users.AsNoTracking();

        var idClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (long.TryParse(idClaim, out var userId))
        {
            return await query.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        }

        var username = principal.Identity?.Name;
        if (string.IsNullOrWhiteSpace(username))
        {
            return null;
        }

        return await query.FirstOrDefaultAsync(u => u.Username == username, cancellationToken);
    }
}
