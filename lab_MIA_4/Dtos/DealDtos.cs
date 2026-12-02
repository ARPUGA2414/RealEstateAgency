using RealEstateAgency.Models;

namespace RealEstateAgency.Dtos;

/// <summary>Вхідна DTO угоди. Валідація — FluentValidation.</summary>
public class SaveDealDto
{
    public string ContractNumber { get; set; } = string.Empty;
    public string PropertyListingId { get; set; } = string.Empty;
    public string BuyerName { get; set; } = string.Empty;
    public string BuyerEmail { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public decimal FinalPrice { get; set; }
    public string SellerRealtorId { get; set; } = string.Empty;
    public string? BuyerRealtorId { get; set; }
    public bool NotaryCleared { get; set; }
}

public class DealDto
{
    public string Id { get; set; } = string.Empty;
    public string ContractNumber { get; set; } = string.Empty;
    public string PropertyListingId { get; set; } = string.Empty;
    public string BuyerName { get; set; } = string.Empty;
    public string BuyerEmail { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public decimal FinalPrice { get; set; }
    public string SellerRealtorId { get; set; } = string.Empty;
    public string? BuyerRealtorId { get; set; }
    public bool NotaryCleared { get; set; }
    public DealStatus Status { get; set; }
    public decimal CommissionRate { get; set; }
    public decimal AgencyCommission { get; set; }
    public decimal SellerRealtorShare { get; set; }
    public decimal BuyerRealtorShare { get; set; }
    public DateTime? ClosedAt { get; set; }
}

/// <summary>Результат закриття угоди.</summary>
public class CloseDealResultDto
{
    public DealDto Deal { get; set; } = new();
    public ListingStatus ListingStatus { get; set; }
}
