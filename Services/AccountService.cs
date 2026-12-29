using System.Security.Claims;
using CalorieTracker.Data;
using CalorieTracker.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CalorieTracker.Services;

public sealed record RegisterResult(bool Succeeded, string? ErrorField = null, string? ErrorMessage = null);

public interface IAccountService
{
    Task<User?> AuthenticateAsync(string username, string password, CancellationToken cancellationToken = default);
    Task<RegisterResult> RegisterAsync(string username, string password, int dailyCalorieGoal, CancellationToken cancellationToken = default);
    ClaimsPrincipal CreateCookiePrincipal(User user);
}

public sealed class AccountService : IAccountService
{
    private const string DuplicateUsernameMessage = "Bu kullanıcı adı zaten alınmış.";
    private readonly CalorieTrackerContext _context;

    public AccountService(CalorieTrackerContext context)
    {
        _context = context;
    }

    public async Task<User?> AuthenticateAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == username, cancellationToken);

        if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.Password))
        {
            return null;
        }

        return user;
    }

    public async Task<RegisterResult> RegisterAsync(
        string username,
        string password,
        int dailyCalorieGoal,
        CancellationToken cancellationToken = default)
    {
        if (!InputValidator.IsValidPassword(password))
        {
            return new RegisterResult(false, "Password", "Şifre en az 8 karakter olmalıdır.");
        }

        var goalError = InputValidator.ValidateGoals(dailyCalorieGoal, null, null, null);
        if (goalError != null)
        {
            return new RegisterResult(false, "DailyCalorieGoal", goalError);
        }

        var userExists = await _context.Users.AnyAsync(u => u.Username == username, cancellationToken);
        if (userExists)
        {
            return new RegisterResult(false, "Username", DuplicateUsernameMessage);
        }

        var user = new User
        {
            Username = username,
            Password = BCrypt.Net.BCrypt.HashPassword(password),
            DailyCalorieGoal = dailyCalorieGoal
        };

        _context.Users.Add(user);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueUsernameViolation(ex))
        {
            return new RegisterResult(false, "Username", DuplicateUsernameMessage);
        }

        return new RegisterResult(true);
    }

    public ClaimsPrincipal CreateCookiePrincipal(User user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    public static bool IsUniqueUsernameViolation(DbUpdateException exception)
    {
        return exception.InnerException switch
        {
            SqlException sqlEx => sqlEx.Number is 2601 or 2627,
            SqliteException sqliteEx => sqliteEx.SqliteErrorCode == 19
                && (sqliteEx.SqliteExtendedErrorCode == 2067
                    || sqliteEx.Message.Contains("UNIQUE constraint failed: Users.Username", StringComparison.OrdinalIgnoreCase)),
            _ => false
        };
    }
}
