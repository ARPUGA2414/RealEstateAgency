using System.ComponentModel.DataAnnotations;
using Xunit;
using RealEstateAgency.Dtos;
using RealEstateAgency.Models;
using RealEstateAgency.Validators;

namespace RealEstateAgency.UnitTests;

public class SaveListingDtoValidatorTests
{
    private readonly SaveListingDtoValidator _validator = new();
    private static SaveListingDto Valid() => TestData.ValidListingDto(TestData.NewId());

    private bool HasError(SaveListingDto dto, string property) =>
        _validator.Validate(dto).Errors.Any(e => e.PropertyName == property);

    [Fact]
    public void ValidDto_Passes() => Assert.True(_validator.Validate(Valid()).IsValid);

    [Theory]
    [InlineData("вул. Хрещатик, 10", true)]
    [InlineData("Хрещатик", false)]                  // немає номера будинку
    [InlineData("1", false)]                         // закороткий
    [InlineData("вул. Лесі Українки @ 5", false)]    // недопустимий символ
    [InlineData("", false)]
    public void Address_Rules(string address, bool valid)
    {
        var dto = Valid(); dto.Address = address;
        Assert.Equal(!valid, HasError(dto, nameof(SaveListingDto.Address)));
    }

    [Theory]
    [InlineData("Печерський", true)]
    [InlineData("Солом'янський", true)]
    [InlineData("Pechersk 2", false)]
    [InlineData("", false)]
    public void District_Rules(string district, bool valid)
    {
        var dto = Valid(); dto.District = district;
        Assert.Equal(!valid, HasError(dto, nameof(SaveListingDto.District)));
    }

    [Theory]
    [InlineData(4.9, false)]
    [InlineData(5, true)]
    [InlineData(100000, true)]
    [InlineData(100001, false)]
    public void TotalArea_Rules(double area, bool valid)
    {
        var dto = Valid(); dto.TotalArea = area;
        Assert.Equal(!valid, HasError(dto, nameof(SaveListingDto.TotalArea)));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void Rooms_Rules(int rooms, bool valid)
    {
        var dto = Valid(); dto.Rooms = rooms;
        Assert.Equal(!valid, HasError(dto, nameof(SaveListingDto.Rooms)));
    }

    [Theory]
    [InlineData(-5, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void Price_MustBePositive(int price, bool valid)
    {
        var dto = Valid(); dto.Price = price;
        Assert.Equal(!valid, HasError(dto, nameof(SaveListingDto.Price)));
    }

    [Fact]
    public void UnknownCurrency_IsRejected()
    {
        var dto = Valid(); dto.Currency = (Currency)99;
        Assert.True(HasError(dto, nameof(SaveListingDto.Currency)));
    }

    [Theory]
    [InlineData("123", false)]
    [InlineData("", false)]
    [InlineData("64b7f0c2a1b2c3d4e5f60718", true)]
    public void RealtorId_MustBeObjectId(string id, bool valid)
    {
        var dto = Valid(); dto.RealtorId = id;
        Assert.Equal(!valid, HasError(dto, nameof(SaveListingDto.RealtorId)));
    }
}

public class SaveDealDtoValidatorTests
{
    private readonly SaveDealDtoValidator _validator = new();
    private static SaveDealDto Valid() => TestData.ValidDealDto(TestData.NewId(), TestData.NewId());

    private bool HasError(SaveDealDto dto, string property) =>
        _validator.Validate(dto).Errors.Any(e => e.PropertyName == property);

    [Fact]
    public void ValidDto_Passes() => Assert.True(_validator.Validate(Valid()).IsValid);

    [Theory]
    [InlineData("SD-2026-0001", true)]
    [InlineData("SD-26-1", false)]
    [InlineData("XX-2026-0001", false)]
    [InlineData("", false)]
    public void ContractNumber_Rules(string number, bool valid)
    {
        var dto = Valid(); dto.ContractNumber = number;
        Assert.Equal(!valid, HasError(dto, nameof(SaveDealDto.ContractNumber)));
    }

    [Theory]
    [InlineData("Іван Петренко", true)]
    [InlineData("Іван Петренко Олексійович", true)]
    [InlineData("Іван", false)]                       // одне слово
    [InlineData("Іван Петр3нко", false)]              // цифра в імені
    [InlineData("", false)]
    public void BuyerName_Rules(string name, bool valid)
    {
        var dto = Valid(); dto.BuyerName = name;
        Assert.Equal(!valid, HasError(dto, nameof(SaveDealDto.BuyerName)));
    }

    [Theory]
    [InlineData("a@b.ua", true)]
    [InlineData("ab.ua", false)]
    [InlineData("a@b", false)]
    public void BuyerEmail_Rules(string email, bool valid)
    {
        var dto = Valid(); dto.BuyerEmail = email;
        Assert.Equal(!valid, HasError(dto, nameof(SaveDealDto.BuyerEmail)));
    }

    [Theory]
    [InlineData("+380501234567", true)]
    [InlineData("0501234567", false)]
    [InlineData("+38050123456", false)]
    public void BuyerPhone_Rules(string phone, bool valid)
    {
        var dto = Valid(); dto.BuyerPhone = phone;
        Assert.Equal(!valid, HasError(dto, nameof(SaveDealDto.BuyerPhone)));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(1, true)]
    public void FinalPrice_MustBePositive(int price, bool valid)
    {
        var dto = Valid(); dto.FinalPrice = price;
        Assert.Equal(!valid, HasError(dto, nameof(SaveDealDto.FinalPrice)));
    }

    [Fact]
    public void BuyerRealtorId_IsOptional()
    {
        var dto = Valid(); dto.BuyerRealtorId = null;
        Assert.False(HasError(dto, nameof(SaveDealDto.BuyerRealtorId)));
    }

    [Fact]
    public void BuyerRealtorId_WhenProvided_MustBeObjectId()
    {
        var dto = Valid(); dto.BuyerRealtorId = "not-an-id";
        Assert.True(HasError(dto, nameof(SaveDealDto.BuyerRealtorId)));
    }
}

public class SaveRealtorDtoValidationTests
{
    private static bool IsValid(SaveRealtorDto dto) =>
        Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), true);

    [Fact]
    public void ValidDto_Passes() => Assert.True(IsValid(TestData.ValidRealtorDto()));

    [Theory]
    [InlineData("+380501234567", true)]
    [InlineData("380501234567", false)]
    [InlineData("+3805012345", false)]
    public void Phone_Format(string phone, bool valid)
    {
        var dto = TestData.ValidRealtorDto(); dto.Phone = phone;
        Assert.Equal(valid, IsValid(dto));
    }

    [Theory]
    [InlineData("RE-123456", true)]
    [InlineData("RE-12345", false)]
    [InlineData("AB-123456", false)]
    public void LicenseNumber_Format(string license, bool valid)
    {
        var dto = TestData.ValidRealtorDto(); dto.LicenseNumber = license;
        Assert.Equal(valid, IsValid(dto));
    }

    [Theory]
    [InlineData("olena@agency.ua", true)]
    [InlineData("olena-agency.ua", false)]
    public void Email_Format(string email, bool valid)
    {
        var dto = TestData.ValidRealtorDto(); dto.Email = email;
        Assert.Equal(valid, IsValid(dto));
    }

    [Theory]
    [InlineData("Ол", false)]                // коротше 3 символів
    [InlineData("Олена Коваленко", true)]
    public void FullName_Length(string name, bool valid)
    {
        var dto = TestData.ValidRealtorDto(); dto.FullName = name;
        Assert.Equal(valid, IsValid(dto));
    }
}

public class PropertyListingModelTests
{
    [Theory]
    [InlineData(ListingStatus.Draft, false)]
    [InlineData(ListingStatus.Listed, true)]
    [InlineData(ListingStatus.UnderOffer, true)]
    [InlineData(ListingStatus.Reserved, false)]
    [InlineData(ListingStatus.Sold, false)]
    public void IsPublic_DependsOnStatus(ListingStatus status, bool expected)
    {
        var listing = TestData.MakeListing(TestData.NewId(), status);
        Assert.Equal(expected, listing.IsPublic);
    }
}
