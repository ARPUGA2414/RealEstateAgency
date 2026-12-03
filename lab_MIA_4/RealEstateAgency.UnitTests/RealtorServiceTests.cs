using Moq;
using Xunit;
using RealEstateAgency.Exceptions;
using RealEstateAgency.Models;
using RealEstateAgency.Repositories;
using RealEstateAgency.Services;

namespace RealEstateAgency.UnitTests;

public class RealtorServiceTests
{
    private readonly Mock<IRealtorRepository> _realtors = new();
    private readonly Mock<IListingRepository> _listings = new();
    private readonly RealtorService _sut;

    public RealtorServiceTests()
    {
        _sut = new RealtorService(_realtors.Object, _listings.Object, TestData.CreateMapper());
    }

    [Fact]
    public async Task GetById_Throws_NotFound_WhenMissing()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(TestData.NewId()));
    }

    [Fact]
    public async Task GetById_ReturnsMappedDto()
    {
        var realtor = TestData.MakeRealtor();
        _realtors.Setup(r => r.GetByIdAsync(realtor.Id!)).ReturnsAsync(realtor);

        var dto = await _sut.GetByIdAsync(realtor.Id!);

        Assert.Equal(realtor.FullName, dto.FullName);
        Assert.Equal(realtor.LicenseNumber, dto.LicenseNumber);
        Assert.True(dto.IsActive);
    }

    [Fact]
    public async Task Create_SavesRealtor_AndReturnsDto()
    {
        var dto = TestData.ValidRealtorDto();

        var result = await _sut.CreateAsync(dto);

        Assert.Equal(dto.LicenseNumber, result.LicenseNumber);
        _realtors.Verify(r => r.CreateAsync(It.Is<Realtor>(x => x.LicenseNumber == dto.LicenseNumber)), Times.Once);
    }

    [Fact]
    public async Task Create_Throws_Conflict_WhenLicenseAlreadyExists()
    {
        var dto = TestData.ValidRealtorDto();
        _realtors.Setup(r => r.GetByLicenseNumberAsync(dto.LicenseNumber)).ReturnsAsync(TestData.MakeRealtor());

        await Assert.ThrowsAsync<ConflictException>(() => _sut.CreateAsync(dto));
        _realtors.Verify(r => r.CreateAsync(It.IsAny<Realtor>()), Times.Never);
    }

    [Fact]
    public async Task Update_Throws_Conflict_WhenLicenseBelongsToAnotherRealtor()
    {
        var realtor = TestData.MakeRealtor();
        var other = TestData.MakeRealtor();
        var dto = TestData.ValidRealtorDto();
        _realtors.Setup(r => r.GetByIdAsync(realtor.Id!)).ReturnsAsync(realtor);
        _realtors.Setup(r => r.GetByLicenseNumberAsync(dto.LicenseNumber)).ReturnsAsync(other);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.UpdateAsync(realtor.Id!, dto));
    }

    [Fact]
    public async Task Update_Allows_KeepingOwnLicense_AndCopiesFields()
    {
        var realtor = TestData.MakeRealtor();
        var dto = TestData.ValidRealtorDto();
        dto.FullName = "Новий Співробітник";
        dto.IsActive = false;
        _realtors.Setup(r => r.GetByIdAsync(realtor.Id!)).ReturnsAsync(realtor);
        _realtors.Setup(r => r.GetByLicenseNumberAsync(dto.LicenseNumber)).ReturnsAsync(realtor);

        var result = await _sut.UpdateAsync(realtor.Id!, dto);

        Assert.Equal("Новий Співробітник", result.FullName);
        Assert.False(result.IsActive);
        _realtors.Verify(r => r.UpdateAsync(realtor), Times.Once);
    }

    [Fact]
    public async Task Delete_Throws_Conflict_WhenRealtorHasListings()
    {
        var realtor = TestData.MakeRealtor();
        _realtors.Setup(r => r.GetByIdAsync(realtor.Id!)).ReturnsAsync(realtor);
        _listings.Setup(r => r.GetByRealtorIdAsync(realtor.Id!))
                 .ReturnsAsync(new List<PropertyListing> { TestData.MakeListing(realtor.Id!) });

        await Assert.ThrowsAsync<ConflictException>(() => _sut.DeleteAsync(realtor.Id!));
        _realtors.Verify(r => r.DeleteAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Delete_Removes_Realtor_WhenNoListings()
    {
        var realtor = TestData.MakeRealtor();
        _realtors.Setup(r => r.GetByIdAsync(realtor.Id!)).ReturnsAsync(realtor);
        _listings.Setup(r => r.GetByRealtorIdAsync(realtor.Id!)).ReturnsAsync(new List<PropertyListing>());

        await _sut.DeleteAsync(realtor.Id!);

        _realtors.Verify(r => r.DeleteAsync(realtor.Id!), Times.Once);
    }
}
