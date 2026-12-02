using System.ComponentModel.DataAnnotations;
using RealEstateAgency.Models;

namespace RealEstateAgency.Dtos;

/// <summary>Вхідна DTO об'єкта нерухомості. Валідація — FluentValidation.</summary>
public class SaveListingDto
{
    public string Address { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public double TotalArea { get; set; }
    public int Rooms { get; set; }
    public decimal Price { get; set; }
    public Currency Currency { get; set; } = Currency.USD;
    public PropertyType PropertyType { get; set; } = PropertyType.Residential;
    public bool HasOwnershipExtract { get; set; }
    public bool HasTechPassport { get; set; }
    public string RealtorId { get; set; } = string.Empty;
}

/// <summary>Вихідна DTO об'єкта нерухомості.</summary>
public class ListingDto
{
    public string Id { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public double TotalArea { get; set; }
    public int Rooms { get; set; }
    public decimal Price { get; set; }
    public Currency Currency { get; set; }
    public PropertyType PropertyType { get; set; }
    public bool HasOwnershipExtract { get; set; }
    public bool HasTechPassport { get; set; }
    public string RealtorId { get; set; } = string.Empty;
    public ListingStatus Status { get; set; }
    public DateTime? ReservedUntil { get; set; }
    public bool IsPublic { get; set; }
    public List<ViewingDto> Viewings { get; set; } = new();
}

public class ViewingDto
{
    public int Id { get; set; }
    public string BuyerName { get; set; } = string.Empty;
    public DateTime ScheduledAt { get; set; }
    public int DurationMinutes { get; set; }
    public bool IsCompleted { get; set; }
    public string? Feedback { get; set; }
    public decimal? OfferedPrice { get; set; }
}

public class ScheduleViewingDto
{
    [Required(ErrorMessage = "Ім'я покупця є обов'язковим.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Ім'я покупця має містити від 3 до 100 символів.")]
    public string BuyerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Вкажіть дату й час перегляду.")]
    public DateTime ScheduledAt { get; set; }

    [Range(15, 240, ErrorMessage = "Тривалість перегляду — від 15 до 240 хвилин.")]
    public int DurationMinutes { get; set; } = 60;
}

public class ViewingFeedbackDto
{
    [Required(ErrorMessage = "Відгук покупця є обов'язковим.")]
    [StringLength(1000, MinimumLength = 3, ErrorMessage = "Відгук має містити від 3 до 1000 символів.")]
    public string Feedback { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "1000000000", ErrorMessage = "Оферта має бути більшою за 0.")]
    public decimal? OfferedPrice { get; set; }

    public bool PriceAgreed { get; set; }
}
