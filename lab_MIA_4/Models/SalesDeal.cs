using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace RealEstateAgency.Models;

/// <summary>Документ колекції "deals".</summary>
public class SalesDeal : IDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string ContractNumber { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.ObjectId)]
    public string PropertyListingId { get; set; } = string.Empty;

    public string BuyerName { get; set; } = string.Empty;
    public string BuyerEmail { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal FinalPrice { get; set; }

    [BsonRepresentation(BsonType.ObjectId)]
    public string SellerRealtorId { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.ObjectId)]
    public string? BuyerRealtorId { get; set; }

    public bool NotaryCleared { get; set; }

    [BsonRepresentation(BsonType.String)]
    public DealStatus Status { get; set; } = DealStatus.Draft;

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal CommissionRate { get; set; }

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal AgencyCommission { get; set; }

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal SellerRealtorShare { get; set; }

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal BuyerRealtorShare { get; set; }

    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime? ClosedAt { get; set; }
}
