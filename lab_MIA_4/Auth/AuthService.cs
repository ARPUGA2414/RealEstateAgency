using Microsoft.Extensions.Options;
using RealEstateAgency.Dtos;
using RealEstateAgency.Exceptions;
using RealEstateAgency.Models;
using RealEstateAgency.Repositories;
using RealEstateAgency.Services;

namespace RealEstateAgency.Auth;

public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly ITokenService _tokens;
    private readonly JwtSettings _jwt;

    public AuthService(IUserRepository users, ITokenService tokens, IOptions<JwtSettings> jwt)
    {
        _users = users;
        _tokens = tokens;
        _jwt = jwt.Value;
    }

    public async Task<TokenResponseDto> RegisterAsync(RegisterDto dto)
    {
        if (await _users.GetByUsernameAsync(dto.Username) is not null)
            throw new ConflictException($"Користувач «{dto.Username}» вже існує.");

        var user = new AppUser
        {
            Username = dto.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = Roles.User   // самореєстрація завжди дає роль User
        };

        await _users.CreateAsync(user);
        return await IssueTokensAsync(user);
    }

    public async Task<TokenResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await _users.GetByUsernameAsync(dto.Username);
        if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new AuthenticationFailedException("Невірне ім'я користувача або пароль.");

        return await IssueTokensAsync(user);
    }

    public async Task<TokenResponseDto> RefreshAsync(string refreshToken)
    {
        var user = await _users.GetByRefreshTokenHashAsync(_tokens.Hash(refreshToken));

        if (user is null || user.RefreshTokenExpiresAt is null || user.RefreshTokenExpiresAt < DateTime.UtcNow)
            throw new AuthenticationFailedException("Refresh-токен недійсний або прострочений.");

        // Ротація: видається нова пара токенів, старий refresh-токен перестає працювати
        return await IssueTokensAsync(user);
    }

    public async Task RevokeAsync(string userId)
    {
        var user = await _users.GetByIdAsync(userId)
            ?? throw new NotFoundException("Користувача не знайдено.");

        user.RefreshTokenHash = null;
        user.RefreshTokenExpiresAt = null;
        await _users.UpdateAsync(user);
    }

    public async Task EnsureAdminAsync(string username, string password)
    {
        if (await _users.GetByUsernameAsync(username) is not null) return;

        await _users.CreateAsync(new AppUser
        {
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = Roles.Admin
        });
    }

    private async Task<TokenResponseDto> IssueTokensAsync(AppUser user)
    {
        var (accessToken, expiresAt) = _tokens.CreateAccessToken(user);
        var refreshToken = _tokens.CreateRefreshToken();

        user.RefreshTokenHash = _tokens.Hash(refreshToken);
        user.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays);
        await _users.UpdateAsync(user);

        return new TokenResponseDto
        {
            Username = user.Username,
            Role = user.Role,
            AccessToken = accessToken,
            AccessTokenExpiresAt = expiresAt,
            RefreshToken = refreshToken
        };
    }
}
