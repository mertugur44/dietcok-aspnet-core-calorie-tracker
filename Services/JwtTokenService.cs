using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CalorieTracker.Models;
using Microsoft.IdentityModel.Tokens;

namespace CalorieTracker.Services;

public interface IJwtTokenService
{
    TokenResponse CreateToken(User user);
}

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public TokenResponse CreateToken(User user)
    {
        var signingKey = _configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey must be configured via User Secrets or environment variables (at least 32 bytes).");
        }

        var issuer = _configuration["Jwt:Issuer"] ?? "DietCok";
        var audience = _configuration["Jwt:Audience"] ?? "DietCokApi";
        var expiryMinutes = int.TryParse(_configuration["Jwt:ExpiryMinutes"], out var configuredMinutes) && configuredMinutes > 0
            ? configuredMinutes
            : 60;

        var expiresAtUtc = DateTime.UtcNow.AddMinutes(expiryMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        var tokenValue = new JwtSecurityTokenHandler().WriteToken(token);
        return new TokenResponse(tokenValue, expiresAtUtc, user.Role);
    }
}
