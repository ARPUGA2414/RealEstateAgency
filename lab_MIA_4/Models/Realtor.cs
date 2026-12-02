using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace RealEstateAgency.Models;

/// <summary>Документ колекції "realtors".</summary>
public class Realtor : IDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
