using FluentValidation;
using Moq;
using Xunit;
using RealEstateAgency.Dtos;
using RealEstateAgency.Exceptions;
using RealEstateAgency.Models;
using RealEstateAgency.Repositories;
using RealEstateAgency.Services;
using RealEstateAgency.Validators;

namespace RealEstateAgency.UnitTests;

public class ListingServiceTests
{
    private readonly Mock<IListingRepository> _listings = new();
    private readonly Mock<IRealtorRepository> _realtors = new();
    private readonly Mock<IDealRepository> _deals = new();
    private readonly ListingService _sut;

    public ListingServiceTests()
    {
        _sut = new ListingService(
            _listings.Object, _realtors.Object, _deals.Object,
            TestData.CreateMapper(), new SaveListingDtoValidator());
    }

    private PropertyListing GivenListing(PropertyListing listing)
    {
        _listings.Setup(r => r.GetByIdAsync(listing.Id!)).ReturnsAsync(listing);
        return listing;
    }

    private Realtor GivenRealtor(Realtor realtor)
    {
        _realtors.Setup(r => r.GetByIdAsync(realtor.Id!)).ReturnsAsync(realtor);
        return realtor;
    }

    // ------------------------------ CRUD ------------------------------

    [Fact]
    public async Task GetById_Throws_NotFound_WhenMissing()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(TestData.NewId()));
    }

    [Fact]
    public async Task Create_SetsStatusDraft_AndSaves()
    {
        var realtor = GivenRealtor(TestData.MakeRealtor());

        var result = await _sut.CreateAsync(TestData.ValidListingDto(realtor.Id!));

        Assert.Equal(ListingStatus.Draft, result.Status);
        _listings.Verify(r => r.CreateAsync(It.Is<PropertyListing>(l => l.Status == ListingStatus.Draft)), Times.Once);
    }

    [Fact]
    public async Task Create_Throws_NotFound_WhenRealtorMissing()
    {
        var dto = TestData.ValidListingDto(TestData.NewId());

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateAsync(dto));
        _listings.Verify(r => r.CreateAsync(It.IsAny<PropertyListing>()), Times.Never);
    }

    [Fact]
    public async Task Create_Throws_ValidationException_ForInvalidDto()
    {
        var realtor = GivenRealtor(TestData.MakeRealtor());
        var dto = TestData.ValidListingDto(realtor.Id!);
        dto.Price = 0;

        await Assert.ThrowsAsync<ValidationException>(() => _sut.CreateAsync(dto));
        _listings.Verify(r => r.CreateAsync(It.IsAny<PropertyListing>()), Times.Never);
    }

    [Fact]
    public async Task Delete_Throws_Conflict_WhenListingHasDeals()
    {
        var listing = GivenListing(TestData.MakeListing(TestData.NewId()));
        _deals.Setup(r => r.GetByListingIdAsync(listing.Id!))
              .ReturnsAsync(new List<SalesDeal> { TestData.MakeDeal(listing.Id!, listing.RealtorId) });

        await Assert.ThrowsAsync<ConflictException>(() => _sut.DeleteAsync(listing.Id!));
        _listings.Verify(r => r.DeleteAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Delete_Removes_Listing_WhenNoDeals()
    {
        var listing = GivenListing(TestData.MakeListing(TestData.NewId()));
        _deals.Setup(r => r.GetByListingIdAsync(listing.Id!)).ReturnsAsync(new List<SalesDeal>());

        await _sut.DeleteAsync(listing.Id!);

        _listings.Verify(r => r.DeleteAsync(listing.Id!), Times.Once);
    }

    // ---------------------- публічний каталог ----------------------

    [Fact]
    public async Task GetPublic_ReturnsOnlyListedAndUnderOffer()
    {
        var rid = TestData.NewId();
        var all = new List<PropertyListing>
        {
            TestData.MakeListing(rid, ListingStatus.Draft),
            TestData.MakeListing(rid, ListingStatus.Listed),
            TestData.MakeListing(rid, ListingStatus.UnderOffer),
            TestData.MakeListing(rid, ListingStatus.Reserved),
            TestData.MakeListing(rid, ListingStatus.Sold)
        };
        _listings.Setup(r => r.GetAllAsync()).ReturnsAsync(all);

        var result = await _sut.GetPublicAsync(null, null);

        Assert.Equal(2, result.Count);
        Assert.All(result, l => Assert.True(l.Status is ListingStatus.Listed or ListingStatus.UnderOffer));
    }

    [Fact]
    public async Task GetPublic_FiltersByTypeAndMaxPrice()
    {
        var rid = TestData.NewId();
        var cheapResidential = TestData.MakeListing(rid, ListingStatus.Listed, PropertyType.Residential, 50000m);
        var expensiveResidential = TestData.MakeListing(rid, ListingStatus.Listed, PropertyType.Residential, 200000m);
        var commercial = TestData.MakeListing(rid, ListingStatus.Listed, PropertyType.Commercial, 60000m);
        _listings.Setup(r => r.GetAllAsync())
                 .ReturnsAsync(new List<PropertyListing> { cheapResidential, expensiveResidential, commercial });

        var result = await _sut.GetPublicAsync(PropertyType.Residential, 100000m);

        var single = Assert.Single(result);
        Assert.Equal(cheapResidential.Id, single.Id);
    }

    // ------------- Бізнес-задача 1: публікація об'єкта -------------

    [Fact]
    public async Task Publish_SetsStatusListed_WhenAllRulesSatisfied()
    {
        var realtor = GivenRealtor(TestData.MakeRealtor());
        var listing = GivenListing(TestData.MakeListing(realtor.Id!));

        var result = await _sut.PublishAsync(listing.Id!);

        Assert.Equal(ListingStatus.Listed, result.Status);
        Assert.True(result.IsPublic);
        _listings.Verify(r => r.UpdateAsync(listing), Times.Once);
    }

    [Fact]
    public async Task Publish_Throws_NotFound_WhenListingMissing()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.PublishAsync(TestData.NewId()));
    }

    [Theory]
    [InlineData(ListingStatus.Listed)]
    [InlineData(ListingStatus.UnderOffer)]
    [InlineData(ListingStatus.Reserved)]
    [InlineData(ListingStatus.Sold)]
    public async Task Publish_Throws_Conflict_WhenStatusIsNotDraft(ListingStatus status)
    {
        var realtor = GivenRealtor(TestData.MakeRealtor());
        var listing = GivenListing(TestData.MakeListing(realtor.Id!, status));

        await Assert.ThrowsAsync<ConflictException>(() => _sut.PublishAsync(listing.Id!));
    }

    [Fact]
    public async Task Publish_Rejects_WhenOwnershipExtractMissing()
    {
        var realtor = GivenRealtor(TestData.MakeRealtor());
        var listing = TestData.MakeListing(realtor.Id!);
        listing.HasOwnershipExtract = false;
        GivenListing(listing);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.PublishAsync(listing.Id!));

        Assert.Contains(ex.Errors, e => e.Contains("витяг"));
        Assert.Equal(ListingStatus.Draft, listing.Status);
        _listings.Verify(r => r.UpdateAsync(It.IsAny<PropertyListing>()), Times.Never);
    }

    [Fact]
    public async Task Publish_Rejects_WhenTechPassportMissing()
    {
        var realtor = GivenRealtor(TestData.MakeRealtor());
        var listing = TestData.MakeListing(realtor.Id!);
        listing.HasTechPassport = false;
        GivenListing(listing);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.PublishAsync(listing.Id!));

        Assert.Contains(ex.Errors, e => e.Contains("технічний паспорт"));
    }

    [Fact]
    public async Task Publish_ReportsAllErrors_WhenBothDocumentsMissing()
    {
        var realtor = GivenRealtor(TestData.MakeRealtor());
        var listing = TestData.MakeListing(realtor.Id!);
        listing.HasOwnershipExtract = false;
        listing.HasTechPassport = false;
        GivenListing(listing);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.PublishAsync(listing.Id!));

        Assert.Equal(2, ex.Errors.Count);
    }

    [Fact]
    public async Task Publish_Rejects_WhenRealtorIsInactive()
    {
        var realtor = GivenRealtor(TestData.MakeRealtor(isActive: false));
        var listing = GivenListing(TestData.MakeListing(realtor.Id!));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.PublishAsync(listing.Id!));

        Assert.Contains(ex.Errors, e => e.Contains("неактивний"));
    }

    [Fact]
    public async Task Publish_Rejects_WhenRealtorDistrictDiffers()
    {
        var realtor = GivenRealtor(TestData.MakeRealtor(district: "Оболонський"));
        var listing = GivenListing(TestData.MakeListing(realtor.Id!, district: "Печерський"));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.PublishAsync(listing.Id!));

        Assert.Contains(ex.Errors, e => e.Contains("районом"));
    }

    [Fact]
    public async Task Publish_ComparesDistrictCaseInsensitively()
    {
        var realtor = GivenRealtor(TestData.MakeRealtor(district: "ПЕЧЕРСЬКИЙ"));
        var listing = GivenListing(TestData.MakeListing(realtor.Id!, district: "печерський"));

        var result = await _sut.PublishAsync(listing.Id!);

        Assert.Equal(ListingStatus.Listed, result.Status);
    }

    [Fact]
    public async Task Publish_Rejects_WhenRealtorNotFound()
    {
        var listing = GivenListing(TestData.MakeListing(TestData.NewId()));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.PublishAsync(listing.Id!));

        Assert.Contains(ex.Errors, e => e.Contains("не знайдено"));
    }

    // -------- Бізнес-задача 2: планування перегляду --------

    private static DateTime FutureSlot(int hoursFromTomorrow = 10) =>
        DateTime.UtcNow.Date.AddDays(2).AddHours(hoursFromTomorrow);

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.Reserved)]
    [InlineData(ListingStatus.Sold)]
    public async Task ScheduleViewing_Throws_Conflict_ForNonViewableStatuses(ListingStatus status)
    {
        var listing = GivenListing(TestData.MakeListing(TestData.NewId(), status));
        var dto = new ScheduleViewingDto { BuyerName = "Марія Шевченко", ScheduledAt = FutureSlot(), DurationMinutes = 60 };

        await Assert.ThrowsAsync<ConflictException>(() => _sut.ScheduleViewingAsync(listing.Id!, dto));
    }

    [Theory]
    [InlineData(ListingStatus.Listed)]
    [InlineData(ListingStatus.UnderOffer)]
    public async Task ScheduleViewing_AddsViewing_ForListedOrUnderOffer(ListingStatus status)
    {
        var listing = GivenListing(TestData.MakeListing(TestData.NewId(), status));
        _listings.Setup(r => r.GetByRealtorIdAsync(listing.RealtorId))
                 .ReturnsAsync(new List<PropertyListing> { listing });
        var dto = new ScheduleViewingDto { BuyerName = "Марія Шевченко", ScheduledAt = FutureSlot(), DurationMinutes = 45 };

        var result = await _sut.ScheduleViewingAsync(listing.Id!, dto);

        Assert.Equal(1, result.Id);
        Assert.Equal(45, result.DurationMinutes);
        Assert.Single(listing.Viewings);
        _listings.Verify(r => r.UpdateAsync(listing), Times.Once);
    }

    [Fact]
    public async Task ScheduleViewing_Throws_BusinessRule_WhenTimeInPast()
    {
        var listing = GivenListing(TestData.MakeListing(TestData.NewId(), ListingStatus.Listed));
        _listings.Setup(r => r.GetByRealtorIdAsync(listing.RealtorId))
                 .ReturnsAsync(new List<PropertyListing> { listing });
        var dto = new ScheduleViewingDto
        {
            BuyerName = "Марія Шевченко",
            ScheduledAt = DateTime.UtcNow.AddDays(-1),
            DurationMinutes = 60
        };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.ScheduleViewingAsync(listing.Id!, dto));
    }

    [Fact]
    public async Task ScheduleViewing_Throws_Conflict_WhenOverlapsRealtorsOtherMeeting()
    {
        var realtorId = TestData.NewId();
        var target = GivenListing(TestData.MakeListing(realtorId, ListingStatus.Listed));
        var other = TestData.MakeListing(realtorId, ListingStatus.Listed);   // інший об'єкт того ж рієлтора
        other.Viewings.Add(new Viewing { Id = 1, BuyerName = "Петро Іваненко", ScheduledAt = FutureSlot(10), DurationMinutes = 60 });
        _listings.Setup(r => r.GetByRealtorIdAsync(realtorId))
                 .ReturnsAsync(new List<PropertyListing> { target, other });
        var dto = new ScheduleViewingDto
        {
            BuyerName = "Марія Шевченко",
            ScheduledAt = FutureSlot(10).AddMinutes(30),   // перетинається з існуючою зустріччю
            DurationMinutes = 60
        };

        await Assert.ThrowsAsync<ConflictException>(() => _sut.ScheduleViewingAsync(target.Id!, dto));
        _listings.Verify(r => r.UpdateAsync(It.IsAny<PropertyListing>()), Times.Never);
    }

    [Fact]
    public async Task ScheduleViewing_Allows_BackToBackMeetings()
    {
        var realtorId = TestData.NewId();
        var listing = GivenListing(TestData.MakeListing(realtorId, ListingStatus.Listed));
        listing.Viewings.Add(new Viewing { Id = 1, BuyerName = "Петро Іваненко", ScheduledAt = FutureSlot(10), DurationMinutes = 60 });
        _listings.Setup(r => r.GetByRealtorIdAsync(realtorId))
                 .ReturnsAsync(new List<PropertyListing> { listing });
        var dto = new ScheduleViewingDto
        {
            BuyerName = "Марія Шевченко",
            ScheduledAt = FutureSlot(10).AddMinutes(60),   // починається рівно, коли закінчується попередня
            DurationMinutes = 60
        };

        var result = await _sut.ScheduleViewingAsync(listing.Id!, dto);

        Assert.Equal(2, result.Id);
    }

    [Fact]
    public async Task ScheduleViewing_IgnoresCompletedMeetings()
    {
        var realtorId = TestData.NewId();
        var listing = GivenListing(TestData.MakeListing(realtorId, ListingStatus.Listed));
        listing.Viewings.Add(new Viewing
        {
            Id = 3, BuyerName = "Петро Іваненко", ScheduledAt = FutureSlot(10), DurationMinutes = 60, IsCompleted = true
        });
        _listings.Setup(r => r.GetByRealtorIdAsync(realtorId))
                 .ReturnsAsync(new List<PropertyListing> { listing });
        var dto = new ScheduleViewingDto { BuyerName = "Марія Шевченко", ScheduledAt = FutureSlot(10), DurationMinutes = 60 };

        var result = await _sut.ScheduleViewingAsync(listing.Id!, dto);

        Assert.Equal(4, result.Id);   // наступний Id після максимального
    }

    // -------- Бізнес-задача 2: фіксація відгуку та оферти --------

    private PropertyListing ListingWithViewing(ListingStatus status = ListingStatus.Listed)
    {
        var listing = TestData.MakeListing(TestData.NewId(), status);
        listing.Viewings.Add(new Viewing { Id = 1, BuyerName = "Марія Шевченко", ScheduledAt = DateTime.UtcNow.AddDays(-1), DurationMinutes = 60 });
        return GivenListing(listing);
    }

    [Fact]
    public async Task RecordFeedback_Throws_NotFound_WhenViewingMissing()
    {
        var listing = ListingWithViewing();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.RecordFeedbackAsync(listing.Id!, 99, new ViewingFeedbackDto { Feedback = "Цікаво" }));
    }

    [Fact]
    public async Task RecordFeedback_Throws_Conflict_WhenAlreadyCompleted()
    {
        var listing = ListingWithViewing();
        listing.Viewings[0].IsCompleted = true;

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.RecordFeedbackAsync(listing.Id!, 1, new ViewingFeedbackDto { Feedback = "Цікаво" }));
    }

    [Fact]
    public async Task RecordFeedback_PriceAgreed_ReservesListingForFiveDays()
    {
        var listing = ListingWithViewing();
        var before = DateTime.UtcNow;

        var result = await _sut.RecordFeedbackAsync(listing.Id!, 1,
            new ViewingFeedbackDto { Feedback = "Згоден на ціну", OfferedPrice = 95000m, PriceAgreed = true });

        Assert.Equal(ListingStatus.Reserved, result.Status);
        Assert.False(result.IsPublic);                       // знято з публічного показу
        Assert.NotNull(result.ReservedUntil);
        Assert.InRange(result.ReservedUntil!.Value, before.AddDays(5), DateTime.UtcNow.AddDays(5));
        Assert.True(listing.Viewings[0].IsCompleted);
        Assert.Equal(95000m, listing.Viewings[0].OfferedPrice);
    }

    [Fact]
    public async Task RecordFeedback_PriceAgreedWithoutOffer_Throws_BusinessRule()
    {
        var listing = ListingWithViewing();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _sut.RecordFeedbackAsync(listing.Id!, 1, new ViewingFeedbackDto { Feedback = "Згоден", PriceAgreed = true }));

        Assert.False(listing.Viewings[0].IsCompleted);
        _listings.Verify(r => r.UpdateAsync(It.IsAny<PropertyListing>()), Times.Never);
    }

    [Fact]
    public async Task RecordFeedback_OfferWithoutAgreement_MovesListedToUnderOffer()
    {
        var listing = ListingWithViewing(ListingStatus.Listed);

        var result = await _sut.RecordFeedbackAsync(listing.Id!, 1,
            new ViewingFeedbackDto { Feedback = "Торгуємось", OfferedPrice = 90000m, PriceAgreed = false });

        Assert.Equal(ListingStatus.UnderOffer, result.Status);
        Assert.Null(result.ReservedUntil);
    }

    [Fact]
    public async Task RecordFeedback_WithoutOffer_KeepsStatus()
    {
        var listing = ListingWithViewing(ListingStatus.Listed);

        var result = await _sut.RecordFeedbackAsync(listing.Id!, 1,
            new ViewingFeedbackDto { Feedback = "Не підійшло" });

        Assert.Equal(ListingStatus.Listed, result.Status);
        Assert.True(listing.Viewings[0].IsCompleted);
    }
}
//[Fact]
//public void TEstFail() => Assert.True(false);
