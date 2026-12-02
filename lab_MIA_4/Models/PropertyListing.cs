using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace RealEstateAgency.Models;

/// <summary>Документ колекції "listings". Перегляди зберігаються як вкладені документи.</summary>
public class PropertyListing : IDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string Address { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public double TotalArea { get; set; }
    public int Rooms { get; set; }

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal Price { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Currency Currency { get; set; } = Currency.USD;

    [BsonRepresentation(BsonType.String)]
    public PropertyType PropertyType { get; set; } = PropertyType.Residential;

    public bool HasOwnershipExtract { get; set; }
    public bool HasTechPassport { get; set; }

    /// <summary>Посилання на документ рієлтора.</summary>
    [BsonRepresentation(BsonType.ObjectId)]
    public string RealtorId { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.String)]
    public ListingStatus Status { get; set; } = ListingStatus.Draft;

    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime? ReservedUntil { get; set; }

    public List<Viewing> Viewings { get; set; } = new();

    [BsonIgnore]
    public bool IsPublic => Status is ListingStatus.Listed or ListingStatus.UnderOffer;
}

/// <summary>Вкладений документ — запланований перегляд.</summary>
public class Viewing
{
    public int Id { get; set; }
    public string BuyerName { get; set; } = string.Empty;

    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime ScheduledAt { get; set; }

    public int DurationMinutes { get; set; } = 60;
    public bool IsCompleted { get; set; }
    public string? Feedback { get; set; }

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal? OfferedPrice { get; set; }
}
