using FluentValidation;
using Moq;
using Xunit;
using RealEstateAgency.Exceptions;
using RealEstateAgency.Models;
using RealEstateAgency.Repositories;
using RealEstateAgency.Services;
using RealEstateAgency.Validators;

namespace RealEstateAgency.UnitTests;

public class DealServiceTests
{
    private readonly Mock<IDealRepository> _deals = new();
    private readonly Mock<IListingRepository> _listings = new();
    private readonly Mock<IRealtorRepository> _realtors = new();
    private readonly DealService _sut;

    public DealServiceTests()
    {
        _sut = new DealService(
            _deals.Object, _listings.Object, _realtors.Object,
            TestData.CreateMapper(), new SaveDealDtoValidator());
    }

    private (PropertyListing listing, SalesDeal deal) GivenReservedDeal(
        PropertyType type = PropertyType.Residential,
        string? buyerRealtorId = null,
        decimal finalPrice = 100000m,
        bool notaryCleared = true,
        DateTime? reservedUntil = null)
    {
        var sellerId = TestData.NewId();
        var listing = TestData.MakeListing(sellerId, ListingStatus.Reserved, type);
        listing.ReservedUntil = reservedUntil ?? DateTime.UtcNow.AddDays(3);
        var deal = TestData.MakeDeal(listing.Id!, sellerId, buyerRealtorId, finalPrice, notaryCleared);

        _listings.Setup(r => r.GetByIdAsync(listing.Id!)).ReturnsAsync(listing);
        _deals.Setup(r => r.GetByIdAsync(deal.Id!)).ReturnsAsync(deal);
        return (listing, deal);
    }

    // ------------- Бізнес-задача 3: закриття угоди та комісія -------------

    [Theory]
    [InlineData(PropertyType.Residential, 100000, 0.03, 3000)]
    [InlineData(PropertyType.Commercial, 100000, 0.04, 4000)]
    [InlineData(PropertyType.Residential, 250000, 0.03, 7500)]
    [InlineData(PropertyType.Commercial, 250000, 0.04, 10000)]
    public async Task Close_CalculatesCommission_ByPropertyType(
        PropertyType type, double price, double expectedRate, double expectedCommission)
    {
        var (_, deal) = GivenReservedDeal(type, finalPrice: (decimal)price);

        var result = await _sut.CloseAsync(deal.Id!);

        Assert.Equal((decimal)expectedRate, result.Deal.CommissionRate);
        Assert.Equal((decimal)expectedCommission, result.Deal.AgencyCommission);
    }

    [Fact]
    public async Task Close_SingleAgent_GetsWholeCommission()
    {
        var (_, deal) = GivenReservedDeal(PropertyType.Residential, buyerRealtorId: null);

        var result = await _sut.CloseAsync(deal.Id!);

        Assert.Equal(3000m, result.Deal.SellerRealtorShare);
        Assert.Equal(0m, result.Deal.BuyerRealtorShare);
    }

    [Fact]
    public async Task Close_TwoAgents_SplitCommissionEvenly()
    {
        var (_, deal) = GivenReservedDeal(PropertyType.Commercial, buyerRealtorId: TestData.NewId());

        var result = await _sut.CloseAsync(deal.Id!);

        Assert.Equal(4000m, result.Deal.AgencyCommission);
        Assert.Equal(2000m, result.Deal.SellerRealtorShare);
        Assert.Equal(2000m, result.Deal.BuyerRealtorShare);
    }

    [Fact]
    public async Task Close_TwoAgents_SharesAlwaysSumToTotal_EvenWithOddCents()
    {
        // 100001 * 3% = 3000.03 — непарна кількість копійок
        var (_, deal) = GivenReservedDeal(PropertyType.Residential, TestData.NewId(), finalPrice: 100001m);

        var result = await _sut.CloseAsync(deal.Id!);

        Assert.Equal(3000.03m, result.Deal.AgencyCommission);
        Assert.Equal(result.Deal.AgencyCommission,
            result.Deal.SellerRealtorShare + result.Deal.BuyerRealtorShare);
    }

    [Fact]
    public async Task Close_WhenBuyerRealtorIsSameAsSeller_DoesNotSplit()
    {
        var (listing, deal) = GivenReservedDeal(PropertyType.Residential);
        deal.BuyerRealtorId = deal.SellerRealtorId;

        var result = await _sut.CloseAsync(deal.Id!);

        Assert.Equal(3000m, result.Deal.SellerRealtorShare);
        Assert.Equal(0m, result.Deal.BuyerRealtorShare);
    }

    [Fact]
    public async Task Close_SetsDealClosed_ListingSold_AndSavesBoth()
    {
        var (listing, deal) = GivenReservedDeal();

        var result = await _sut.CloseAsync(deal.Id!);

        Assert.Equal(DealStatus.Closed, result.Deal.Status);
        Assert.NotNull(result.Deal.ClosedAt);
        Assert.Equal(ListingStatus.Sold, result.ListingStatus);
        Assert.Equal(ListingStatus.Sold, listing.Status);
        Assert.Null(listing.ReservedUntil);
        _deals.Verify(r => r.UpdateAsync(deal), Times.Once);
        _listings.Verify(r => r.UpdateAsync(listing), Times.Once);
    }

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.Listed)]
    [InlineData(ListingStatus.UnderOffer)]
    [InlineData(ListingStatus.Sold)]
    public async Task Close_Rejects_WhenListingIsNotReserved(ListingStatus status)
    {
        var (listing, deal) = GivenReservedDeal();
        listing.Status = status;

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CloseAsync(deal.Id!));

        Assert.Contains(ex.Errors, e => e.Contains("зарезервованого"));
        _deals.Verify(r => r.UpdateAsync(It.IsAny<SalesDeal>()), Times.Never);
        _listings.Verify(r => r.UpdateAsync(It.IsAny<PropertyListing>()), Times.Never);
    }

    [Fact]
    public async Task Close_Rejects_WhenNotaryNotCleared()
    {
        var (_, deal) = GivenReservedDeal(notaryCleared: false);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CloseAsync(deal.Id!));

        Assert.Contains(ex.Errors, e => e.Contains("нотаріальну"));
        Assert.Equal(DealStatus.Draft, deal.Status);
    }

    [Fact]
    public async Task Close_Rejects_WhenReservationExpired()
    {
        var (_, deal) = GivenReservedDeal(reservedUntil: DateTime.UtcNow.AddDays(-1));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CloseAsync(deal.Id!));

        Assert.Contains(ex.Errors, e => e.Contains("5 днів"));
    }

    [Fact]
    public async Task Close_ReportsAllErrors_WhenSeveralRulesBroken()
    {
        var (listing, deal) = GivenReservedDeal(notaryCleared: false);
        listing.Status = ListingStatus.Listed;

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CloseAsync(deal.Id!));

        Assert.Equal(2, ex.Errors.Count);
    }

    [Fact]
    public async Task Close_Throws_Conflict_WhenAlreadyClosed()
    {
        var (_, deal) = GivenReservedDeal();
        deal.Status = DealStatus.Closed;

        await Assert.ThrowsAsync<ConflictException>(() => _sut.CloseAsync(deal.Id!));
    }

    [Fact]
    public async Task Close_Throws_NotFound_WhenDealMissing()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.CloseAsync(TestData.NewId()));
    }

    [Fact]
    public async Task Close_Throws_BusinessRule_WhenListingMissing()
    {
        var deal = TestData.MakeDeal(TestData.NewId(), TestData.NewId());
        _deals.Setup(r => r.GetByIdAsync(deal.Id!)).ReturnsAsync(deal);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CloseAsync(deal.Id!));
    }

    // ------------------------------ CRUD ------------------------------

    private (PropertyListing listing, Realtor seller) GivenListingWithSeller()
    {
        var seller = TestData.MakeRealtor();
        var listing = TestData.MakeListing(seller.Id!, ListingStatus.Reserved);
        _listings.Setup(r => r.GetByIdAsync(listing.Id!)).ReturnsAsync(listing);
        _realtors.Setup(r => r.GetByIdAsync(seller.Id!)).ReturnsAsync(seller);
        return (listing, seller);
    }

    [Fact]
    public async Task Create_SavesDealAsDraft()
    {
        var (listing, seller) = GivenListingWithSeller();
        var dto = TestData.ValidDealDto(listing.Id!, seller.Id!);

        var result = await _sut.CreateAsync(dto);

        Assert.Equal(DealStatus.Draft, result.Status);
        Assert.Equal(dto.ContractNumber, result.ContractNumber);
        _deals.Verify(r => r.CreateAsync(It.IsAny<SalesDeal>()), Times.Once);
    }

    [Fact]
    public async Task Create_Throws_Conflict_WhenContractNumberExists()
    {
        var (listing, seller) = GivenListingWithSeller();
        var dto = TestData.ValidDealDto(listing.Id!, seller.Id!);
        _deals.Setup(r => r.GetByContractNumberAsync(dto.ContractNumber))
              .ReturnsAsync(TestData.MakeDeal(listing.Id!, seller.Id!));

        await Assert.ThrowsAsync<ConflictException>(() => _sut.CreateAsync(dto));
        _deals.Verify(r => r.CreateAsync(It.IsAny<SalesDeal>()), Times.Never);
    }

    [Fact]
    public async Task Create_Throws_BusinessRule_WhenSellerIsNotListingRealtor()
    {
        var (listing, _) = GivenListingWithSeller();
        var otherRealtor = TestData.MakeRealtor();
        _realtors.Setup(r => r.GetByIdAsync(otherRealtor.Id!)).ReturnsAsync(otherRealtor);
        var dto = TestData.ValidDealDto(listing.Id!, otherRealtor.Id!);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(dto));
    }

    [Fact]
    public async Task Create_Throws_NotFound_WhenListingMissing()
    {
        var dto = TestData.ValidDealDto(TestData.NewId(), TestData.NewId());

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateAsync(dto));
    }

    [Fact]
    public async Task Create_Throws_NotFound_WhenBuyerRealtorMissing()
    {
        var (listing, seller) = GivenListingWithSeller();
        var dto = TestData.ValidDealDto(listing.Id!, seller.Id!, buyerRealtorId: TestData.NewId());

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateAsync(dto));
    }

    [Fact]
    public async Task Create_Throws_ValidationException_ForInvalidContractNumber()
    {
        var (listing, seller) = GivenListingWithSeller();
        var dto = TestData.ValidDealDto(listing.Id!, seller.Id!);
        dto.ContractNumber = "WRONG";

        await Assert.ThrowsAsync<ValidationException>(() => _sut.CreateAsync(dto));
    }

    [Fact]
    public async Task Update_Throws_Conflict_WhenDealIsClosed()
    {
        var deal = TestData.MakeDeal(TestData.NewId(), TestData.NewId());
        deal.Status = DealStatus.Closed;
        _deals.Setup(r => r.GetByIdAsync(deal.Id!)).ReturnsAsync(deal);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.UpdateAsync(deal.Id!, TestData.ValidDealDto(deal.PropertyListingId, deal.SellerRealtorId)));
    }

    [Fact]
    public async Task Update_Throws_Conflict_WhenContractNumberBelongsToAnotherDeal()
    {
        var (listing, seller) = GivenListingWithSeller();
        var deal = TestData.MakeDeal(listing.Id!, seller.Id!);
        var another = TestData.MakeDeal(listing.Id!, seller.Id!);
        _deals.Setup(r => r.GetByIdAsync(deal.Id!)).ReturnsAsync(deal);
        _deals.Setup(r => r.GetByContractNumberAsync("SD-2026-0001")).ReturnsAsync(another);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.UpdateAsync(deal.Id!, TestData.ValidDealDto(listing.Id!, seller.Id!)));
    }

    [Fact]
    public async Task Delete_Throws_Conflict_WhenDealIsClosed()
    {
        var deal = TestData.MakeDeal(TestData.NewId(), TestData.NewId());
        deal.Status = DealStatus.Closed;
        _deals.Setup(r => r.GetByIdAsync(deal.Id!)).ReturnsAsync(deal);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.DeleteAsync(deal.Id!));
        _deals.Verify(r => r.DeleteAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Delete_Removes_DraftDeal()
    {
        var deal = TestData.MakeDeal(TestData.NewId(), TestData.NewId());
        _deals.Setup(r => r.GetByIdAsync(deal.Id!)).ReturnsAsync(deal);

        await _sut.DeleteAsync(deal.Id!);

        _deals.Verify(r => r.DeleteAsync(deal.Id!), Times.Once);
    }
}
