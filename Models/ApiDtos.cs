using System.ComponentModel.DataAnnotations;

namespace CalorieTracker.Models;

public sealed record FoodResponse(
    long Id,
    string Name,
    int Calories,
    double? Protein,
    double? Carbs,
    double? Fat);

public sealed class CreateFoodRequest
{
    [Required(ErrorMessage = "Besin adı zorunludur.")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Besin adı 1 ile 200 karakter arasında olmalıdır.")]
    public string Name { get; set; } = string.Empty;

    [Range(0, 10000, ErrorMessage = "Kalori değeri 0 ile 10000 arasında olmalıdır.")]
    public int Calories { get; set; }

    [Range(0, 1000, ErrorMessage = "Protein değeri 0 ile 1000 arasında olmalıdır.")]
    public double? Protein { get; set; }

    [Range(0, 1000, ErrorMessage = "Karbonhidrat değeri 0 ile 1000 arasında olmalıdır.")]
    public double? Carbs { get; set; }

    [Range(0, 1000, ErrorMessage = "Yağ değeri 0 ile 1000 arasında olmalıdır.")]
    public double? Fat { get; set; }
}

public sealed class TokenRequest
{
    [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string Password { get; set; } = string.Empty;
}

public sealed record TokenResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string Role);
