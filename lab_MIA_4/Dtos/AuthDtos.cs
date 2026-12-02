using System.ComponentModel.DataAnnotations;

namespace RealEstateAgency.Dtos;

public class RegisterDto
{
    [Required(ErrorMessage = "Ім'я користувача є обов'язковим.")]
    [RegularExpression(@"^[A-Za-z0-9_]{3,30}$", ErrorMessage = "Ім'я користувача: 3–30 символів (латиниця, цифри, _).")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Пароль є обов'язковим.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Пароль має містити щонайменше 6 символів.")]
    public string Password { get; set; } = string.Empty;
}

public class LoginDto
{
    [Required] public string Username { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public class RefreshRequestDto
{
    [Required(ErrorMessage = "Refresh-токен є обов'язковим.")]
    public string RefreshToken { get; set; } = string.Empty;
}

public class TokenResponseDto
{
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string AccessToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiresAt { get; set; }
    public string RefreshToken { get; set; } = string.Empty;
}
