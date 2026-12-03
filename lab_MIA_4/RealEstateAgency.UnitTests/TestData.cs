using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using RealEstateAgency.Dtos;
using RealEstateAgency.Mapping;
using RealEstateAgency.Models;

namespace RealEstateAgency.UnitTests;

/// <summary>Фабрики тестових даних та справжній AutoMapper з профілем проєкту.</summary>
internal static class TestData
{
    public static string NewId() => ObjectId.GenerateNewId().ToString();

    public static IMapper CreateMapper()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAutoMapper(cfg => cfg.AddProfile<MappingProfile>());
        return services.BuildServiceProvider().GetRequiredService<IMapper>();
    }

    public static Realtor MakeRealtor(string? id = null, string district = "Печерський", bool isActive = true) => new()
    {
        Id = id ?? NewId(),
        FullName = "Олена Коваленко",
        Email = "olena@agency.ua",
        Phone = "+380501234567",
        LicenseNumber = "RE-123456",
        District = district,
        IsActive = isActive
    };

    public static PropertyListing MakeListing(
        string realtorId,
        ListingStatus status = ListingStatus.Draft,
        PropertyType type = PropertyType.Residential,
        decimal price = 100000m,
        string district = "Печерський") => new()
    {
        Id = NewId(),
        Address = "вул. Хрещатик, 10",
        District = district,
        TotalArea = 65.5,
        Rooms = 2,
        Price = price,
        Currency = Currency.USD,
        PropertyType = type,
        HasOwnershipExtract = true,
        HasTechPassport = true,
        RealtorId = realtorId,
        Status = status
    };

    public static SalesDeal MakeDeal(
        string listingId,
        string sellerRealtorId,
        string? buyerRealtorId = null,
        decimal finalPrice = 100000m,
        bool notaryCleared = true) => new()
    {
        Id = NewId(),
        ContractNumber = "SD-2026-0001",
        PropertyListingId = listingId,
        BuyerName = "Іван Петренко",
        BuyerEmail = "ivan@mail.ua",
        BuyerPhone = "+380671112233",
        FinalPrice = finalPrice,
        SellerRealtorId = sellerRealtorId,
        BuyerRealtorId = buyerRealtorId,
        NotaryCleared = notaryCleared,
        Status = DealStatus.Draft
    };

    public static SaveListingDto ValidListingDto(string realtorId) => new()
    {
        Address = "вул. Хрещатик, 10",
        District = "Печерський",
        TotalArea = 65.5,
        Rooms = 2,
        Price = 100000m,
        Currency = Currency.USD,
        PropertyType = PropertyType.Residential,
        HasOwnershipExtract = true,
        HasTechPassport = true,
        RealtorId = realtorId
    };

    public static SaveDealDto ValidDealDto(string listingId, string sellerRealtorId, string? buyerRealtorId = null) => new()
    {
        ContractNumber = "SD-2026-0001",
        PropertyListingId = listingId,
        BuyerName = "Іван Петренко",
        BuyerEmail = "ivan@mail.ua",
        BuyerPhone = "+380671112233",
        FinalPrice = 100000m,
        SellerRealtorId = sellerRealtorId,
        BuyerRealtorId = buyerRealtorId,
        NotaryCleared = true
    };

    public static SaveRealtorDto ValidRealtorDto() => new()
    {
        FullName = "Олена Коваленко",
        Email = "olena@agency.ua",
        Phone = "+380501234567",
        LicenseNumber = "RE-123456",
        District = "Печерський",
        IsActive = true
    };
}
