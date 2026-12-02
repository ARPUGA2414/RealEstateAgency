using AutoMapper;
using FluentValidation;
using RealEstateAgency.Dtos;
using RealEstateAgency.Exceptions;
using RealEstateAgency.Models;
using RealEstateAgency.Repositories;

namespace RealEstateAgency.Services;

public class DealService : IDealService
{
    private const decimal ResidentialRate = 0.03m;
    private const decimal CommercialRate = 0.04m;

    private readonly IDealRepository _deals;
    private readonly IListingRepository _listings;
    private readonly IRealtorRepository _realtors;
    private readonly IMapper _mapper;
    private readonly IValidator<SaveDealDto> _validator;

    public DealService(
        IDealRepository deals,
        IListingRepository listings,
        IRealtorRepository realtors,
        IMapper mapper,
        IValidator<SaveDealDto> validator)
    {
        _deals = deals;
        _listings = listings;
        _realtors = realtors;
        _mapper = mapper;
        _validator = validator;
    }

    // ---------------------------- CRUD ----------------------------

    public async Task<IReadOnlyList<DealDto>> GetAllAsync() =>
        _mapper.Map<List<DealDto>>(await _deals.GetAllAsync());

    public async Task<DealDto> GetByIdAsync(string id) =>
        _mapper.Map<DealDto>(await GetOrThrowAsync(id));

    public async Task<IReadOnlyList<DealDto>> GetByListingAsync(string listingId) =>
        _mapper.Map<List<DealDto>>(await _deals.GetByListingIdAsync(listingId));

    public async Task<DealDto> CreateAsync(SaveDealDto dto)
    {
        await _validator.ValidateAndThrowAsync(dto);
        await CheckReferencesAsync(dto);

        if (await _deals.GetByContractNumberAsync(dto.ContractNumber) is not null)
            throw new ConflictException($"Договір {dto.ContractNumber} вже існує.");

        var deal = _mapper.Map<SalesDeal>(dto);
        deal.Status = DealStatus.Draft;

        await _deals.CreateAsync(deal);
        return _mapper.Map<DealDto>(deal);
    }

    public async Task<DealDto> UpdateAsync(string id, SaveDealDto dto)
    {
        var deal = await GetOrThrowAsync(id);

        if (deal.Status == DealStatus.Closed)
            throw new ConflictException("Закриту угоду змінювати не можна.");

        await _validator.ValidateAndThrowAsync(dto);
        await CheckReferencesAsync(dto);

        var sameContract = await _deals.GetByContractNumberAsync(dto.ContractNumber);
        if (sameContract is not null && sameContract.Id != id)
            throw new ConflictException($"Договір {dto.ContractNumber} вже існує.");

        _mapper.Map(dto, deal);
        await _deals.UpdateAsync(deal);
        return _mapper.Map<DealDto>(deal);
    }

    public async Task DeleteAsync(string id)
    {
        var deal = await GetOrThrowAsync(id);

        if (deal.Status == DealStatus.Closed)
            throw new ConflictException("Закриту угоду видаляти не можна.");

        await _deals.DeleteAsync(id);
    }

    // ----------- Бізнес-задача 3: укладання договору й комісія -----------

    public async Task<CloseDealResultDto> CloseAsync(string id)
    {
        var deal = await GetOrThrowAsync(id);

        if (deal.Status == DealStatus.Closed)
            throw new ConflictException("Угоду вже закрито.");

        var listing = await _listings.GetByIdAsync(deal.PropertyListingId)
            ?? throw new BusinessRuleException("Об'єкт угоди не знайдено.", new[] { "PropertyListingId недійсний." });

        var errors = new List<string>();

        if (listing.Status != ListingStatus.Reserved)
            errors.Add($"Угода укладається лише для зарезервованого об'єкта (поточний статус: {listing.Status}).");
        else if (listing.ReservedUntil is not null && listing.ReservedUntil < DateTime.UtcNow)
            errors.Add("Термін резервування об'єкта (5 днів) закінчився.");

        if (!deal.NotaryCleared)
            errors.Add("Не підтверджено нотаріальну чистоту документів.");

        if (errors.Count > 0)
            throw new BusinessRuleException("Угоду не можна закрити.", errors);

        // Комісія агентства: 3% (житлова) / 4% (комерційна)
        var rate = listing.PropertyType == PropertyType.Residential ? ResidentialRate : CommercialRate;
        var total = Math.Round(deal.FinalPrice * rate, 2);

        if (!string.IsNullOrEmpty(deal.BuyerRealtorId) && deal.BuyerRealtorId != deal.SellerRealtorId)
        {
            // Два агенти (продавця та покупця) — комісія ділиться порівну
            deal.SellerRealtorShare = Math.Round(total / 2, 2);
            deal.BuyerRealtorShare = total - deal.SellerRealtorShare;
        }
        else
        {
            deal.SellerRealtorShare = total;
            deal.BuyerRealtorShare = 0;
        }

        deal.CommissionRate = rate;
        deal.AgencyCommission = total;
        deal.Status = DealStatus.Closed;
        deal.ClosedAt = DateTime.UtcNow;

        listing.Status = ListingStatus.Sold;
        listing.ReservedUntil = null;

        await _deals.UpdateAsync(deal);
        await _listings.UpdateAsync(listing);

        return new CloseDealResultDto
        {
            Deal = _mapper.Map<DealDto>(deal),
            ListingStatus = listing.Status
        };
    }

    // ------------------------- допоміжні методи -------------------------

    private async Task<SalesDeal> GetOrThrowAsync(string id) =>
        await _deals.GetByIdAsync(id)
        ?? throw new NotFoundException($"Угоду з Id={id} не знайдено.");

    /// <summary>Перевіряє, що пов'язані об'єкт і рієлтори існують.</summary>
    private async Task CheckReferencesAsync(SaveDealDto dto)
    {
        var listing = await _listings.GetByIdAsync(dto.PropertyListingId)
            ?? throw new NotFoundException($"Об'єкт з Id={dto.PropertyListingId} не знайдено.");

        if (await _realtors.GetByIdAsync(dto.SellerRealtorId) is null)
            throw new NotFoundException($"Агента продавця з Id={dto.SellerRealtorId} не знайдено.");

        if (dto.SellerRealtorId != listing.RealtorId)
            throw new BusinessRuleException("Невірний агент продавця.",
                new[] { "Агент продавця має збігатися з рієлтором, закріпленим за об'єктом." });

        if (!string.IsNullOrEmpty(dto.BuyerRealtorId) && await _realtors.GetByIdAsync(dto.BuyerRealtorId) is null)
            throw new NotFoundException($"Агента покупця з Id={dto.BuyerRealtorId} не знайдено.");
    }
}
