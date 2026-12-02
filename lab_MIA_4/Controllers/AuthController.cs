using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstateAgency.Dtos;
using RealEstateAgency.Models;
using RealEstateAgency.Services;

namespace RealEstateAgency.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth)
    {
        _auth = auth;
    }

    /// <summary>Реєстрація нового користувача (роль User).</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<TokenResponseDto>> Register(RegisterDto dto) =>
        Ok(await _auth.RegisterAsync(dto));

    /// <summary>Вхід: повертає access- та refresh-токени.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<TokenResponseDto>> Login(LoginDto dto) =>
        Ok(await _auth.LoginAsync(dto));

    /// <summary>Оновлення пари токенів за refresh-токеном.</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<TokenResponseDto>> Refresh(RefreshRequestDto dto) =>
        Ok(await _auth.RefreshAsync(dto.RefreshToken));

    /// <summary>Анулювання refresh-токена поточного користувача (вихід).</summary>
    [HttpPost("revoke")]
    [Authorize]
    public async Task<IActionResult> Revoke()
    {
        await _auth.RevokeAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return NoContent();
    }

    /// <summary>Тестовий метод: доступний будь-якому автентифікованому користувачу.</summary>
    [HttpGet("me")]
    [Authorize]
    public IActionResult Me() => Ok(new
    {
        id = User.FindFirstValue(ClaimTypes.NameIdentifier),
        username = User.FindFirstValue(ClaimTypes.Name),
        role = User.FindFirstValue(ClaimTypes.Role)
    });

    /// <summary>Тестовий метод: доступний лише ролі Admin.</summary>
    [HttpGet("admin-only")]
    [Authorize(Roles = Roles.Admin)]
    public IActionResult AdminOnly() => Ok(new { message = "Вітаємо, адміністраторе! Доступ дозволено." });
}
