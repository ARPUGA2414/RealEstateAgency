using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace RealEstateAgency.Models;

/// <summary>Користувач системи (колекція "users"), роль User або Admin.</summary>
public class AppUser : IDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = Roles.User;

    /// <summary>SHA-256 хеш поточного refresh-токена (сам токен у БД не зберігається).</summary>
    public string? RefreshTokenHash { get; set; }

    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime? RefreshTokenExpiresAt { get; set; }
}

public static class Roles
{
    public const string User = "User";
    public const string Admin = "Admin";
}
