using AutoMapper;
using FluentValidation;
using RealEstateAgency.Dtos;
using RealEstateAgency.Exceptions;
using RealEstateAgency.Models;
using RealEstateAgency.Repositories;

namespace RealEstateAgency.Services;

public class ListingService : IListingService
{
    private const int ReservationDays = 5;

    private readonly IListingRepository _listings;
    private readonly IRealtorRepository _realtors;
    private readonly IDealRepository _deals;
    private readonly IMapper _mapper;
    private readonly IValidator<SaveListingDto> _validator;

    public ListingService(
        IListingRepository listings,
        IRealtorRepository realtors,
        IDealRepository deals,
        IMapper mapper,
        IValidator<SaveListingDto> validator)
    {
        _listings = listings;
        _realtors = realtors;
        _deals = deals;
        _mapper = mapper;
        _validator = validator;
    }

    // ---------------------------- CRUD ----------------------------

    public async Task<IReadOnlyList<ListingDto>> GetAllAsync() =>
        _mapper.Map<List<ListingDto>>(await _listings.GetAllAsync());

    public async Task<ListingDto> GetByIdAsync(string id) =>
        _mapper.Map<ListingDto>(await GetOrThrowAsync(id));

    public async Task<IReadOnlyList<ListingDto>> GetPublicAsync(PropertyType? type, decimal? maxPrice)
    {
        var query = (await _listings.GetAllAsync()).Where(l => l.IsPublic);
        if (type.HasValue) query = query.Where(l => l.PropertyType == type.Value);
        if (maxPrice.HasValue) query = query.Where(l => l.Price <= maxPrice.Value);
        return _mapper.Map<List<ListingDto>>(query.ToList());
    }

    public async Task<IReadOnlyList<ListingDto>> GetByRealtorAsync(string realtorId)
    {
        if (await _realtors.GetByIdAsync(realtorId) is null)
            throw new NotFoundException($"Рієлтора з Id={realtorId} не знайдено.");

        return _mapper.Map<List<ListingDto>>(await _listings.GetByRealtorIdAsync(realtorId));
    }

    public async Task<ListingDto> CreateAsync(SaveListingDto dto)
    {
        await _validator.ValidateAndThrowAsync(dto);
        await EnsureRealtorExistsAsync(dto.RealtorId);

        var listing = _mapper.Map<PropertyListing>(dto);
        listing.Status = ListingStatus.Draft;

        await _listings.CreateAsync(listing);
        return _mapper.Map<ListingDto>(listing);
    }

    public async Task<ListingDto> UpdateAsync(string id, SaveListingDto dto)
    {
        var listing = await GetOrThrowAsync(id);

        await _validator.ValidateAndThrowAsync(dto);
        await EnsureRealtorExistsAsync(dto.RealtorId);

        // Статус, бронювання та перегляди в DTO відсутні й тому не змінюються
        _mapper.Map(dto, listing);

        await _listings.UpdateAsync(listing);
        return _mapper.Map<ListingDto>(listing);
    }

    public async Task DeleteAsync(string id)
    {
        await GetOrThrowAsync(id);

        if ((await _deals.GetByListingIdAsync(id)).Count > 0)
            throw new ConflictException("Неможливо видалити об'єкт, по якому є угоди.");

        await _listings.DeleteAsync(id);
    }

    // ------------------ Бізнес-задача 1: публікація ------------------

    public async Task<ListingDto> PublishAsync(string id)
    {
        var listing = await GetOrThrowAsync(id);

        if (listing.Status != ListingStatus.Draft)
            throw new ConflictException($"Публікувати можна лише об'єкт у статусі Draft (поточний: {listing.Status}).");

        // Технічні параметри: адреса, площа, кількість кімнат, вартість і валюта
        await _validator.ValidateAndThrowAsync(_mapper.Map<SaveListingDto>(listing));

        var errors = new List<string>();

        if (!listing.HasOwnershipExtract)
            errors.Add("Не завантажено витяг з реєстру прав власності.");
        if (!listing.HasTechPassport)
            errors.Add("Не завантажено технічний паспорт.");

        var realtor = await _realtors.GetByIdAsync(listing.RealtorId);
        if (realtor is null)
        {
            errors.Add("Закріпленого рієлтора не знайдено.");
        }
        else
        {
            if (!realtor.IsActive)
                errors.Add("Рієлтор неактивний (IsActive = false).");
            if (!string.Equals(realtor.District, listing.District, StringComparison.OrdinalIgnoreCase))
                errors.Add($"Рієлтор закріплений за районом «{realtor.District}», а об'єкт розташований у районі «{listing.District}».");
        }

        if (errors.Count > 0)
            throw new BusinessRuleException("Публікацію відхилено.", errors);

        listing.Status = ListingStatus.Listed;
        await _listings.UpdateAsync(listing);
        return _mapper.Map<ListingDto>(listing);
    }

    // -------------- Бізнес-задача 2: перегляди та інтерес --------------

    public async Task<IReadOnlyList<ViewingDto>> GetViewingsAsync(string id) =>
        _mapper.Map<List<ViewingDto>>((await GetOrThrowAsync(id)).Viewings);

    public async Task<ViewingDto> ScheduleViewingAsync(string id, ScheduleViewingDto dto)
    {
        var listing = await GetOrThrowAsync(id);

        if (listing.Status is not (ListingStatus.Listed or ListingStatus.UnderOffer))
            throw new ConflictException(
                $"Перегляд можливий лише для об'єктів у статусі Listed або UnderOffer (поточний: {listing.Status}).");

        var start = NormalizeUtc(dto.ScheduledAt);
        var end = start.AddMinutes(dto.DurationMinutes);

        if (start <= DateTime.UtcNow)
            throw new BusinessRuleException("Час перегляду має бути в майбутньому (UTC).",
                new[] { "scheduledAt вказує на минулий час." });

        // Усі активні зустрічі закріпленого рієлтора по всіх його об'єктах
        var conflict = (await _listings.GetByRealtorIdAsync(listing.RealtorId))
            .SelectMany(l => l.Viewings.Select(v => new { Listing = l, Viewing = v }))
            .FirstOrDefault(x => !x.Viewing.IsCompleted
                && start < x.Viewing.ScheduledAt.AddMinutes(x.Viewing.DurationMinutes)
                && x.Viewing.ScheduledAt < end);

        if (conflict is not null)
            throw new ConflictException(
                $"Час конфліктує з іншою зустріччю рієлтора (об'єкт Id={conflict.Listing.Id}, початок {conflict.Viewing.ScheduledAt:yyyy-MM-dd HH:mm}).");

        var viewing = new Viewing
        {
            Id = listing.Viewings.Count == 0 ? 1 : listing.Viewings.Max(v => v.Id) + 1,
            BuyerName = dto.BuyerName,
            ScheduledAt = start,
            DurationMinutes = dto.DurationMinutes
        };

        listing.Viewings.Add(viewing);
        await _listings.UpdateAsync(listing);
        return _mapper.Map<ViewingDto>(viewing);
    }

    public async Task<ListingDto> RecordFeedbackAsync(string id, int viewingId, ViewingFeedbackDto dto)
    {
        var listing = await GetOrThrowAsync(id);

        var viewing = listing.Viewings.FirstOrDefault(v => v.Id == viewingId)
            ?? throw new NotFoundException($"Перегляд з Id={viewingId} не знайдено.");

        if (viewing.IsCompleted)
            throw new ConflictException("Відгук по цьому перегляду вже зафіксовано.");

        if (dto.PriceAgreed && dto.OfferedPrice is null)
            throw new BusinessRuleException("Для погодження ціни потрібна оферта.",
                new[] { "Вкажіть offeredPrice." });

        viewing.IsCompleted = true;
        viewing.Feedback = dto.Feedback;
        viewing.OfferedPrice = dto.OfferedPrice;

        if (dto.PriceAgreed)
        {
            // Згода сторін: Reserved на 5 днів, об'єкт знімається з публічного показу
            listing.Status = ListingStatus.Reserved;
            listing.ReservedUntil = DateTime.UtcNow.AddDays(ReservationDays);
        }
        else if (dto.OfferedPrice.HasValue && listing.Status == ListingStatus.Listed)
        {
            listing.Status = ListingStatus.UnderOffer;
        }

        await _listings.UpdateAsync(listing);
        return _mapper.Map<ListingDto>(listing);
    }

    // ------------------------- допоміжні методи -------------------------

    private static DateTime NormalizeUtc(DateTime value) =>
        value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();

    private async Task<PropertyListing> GetOrThrowAsync(string id) =>
        await _listings.GetByIdAsync(id)
        ?? throw new NotFoundException($"Об'єкт з Id={id} не знайдено.");

    private async Task EnsureRealtorExistsAsync(string realtorId)
    {
        if (await _realtors.GetByIdAsync(realtorId) is null)
            throw new NotFoundException($"Рієлтора з Id={realtorId} не знайдено.");
    }
}
