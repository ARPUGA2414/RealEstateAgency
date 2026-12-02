using RealEstateAgency.Dtos;
using RealEstateAgency.Models;

namespace RealEstateAgency.Services;

public interface IRealtorService
{
    Task<IReadOnlyList<RealtorDto>> GetAllAsync();
    Task<RealtorDto> GetByIdAsync(string id);
    Task<RealtorDto> CreateAsync(SaveRealtorDto dto);
    Task<RealtorDto> UpdateAsync(string id, SaveRealtorDto dto);
    Task DeleteAsync(string id);
}

public interface IListingService
{
    Task<IReadOnlyList<ListingDto>> GetAllAsync();
    Task<ListingDto> GetByIdAsync(string id);
    Task<IReadOnlyList<ListingDto>> GetPublicAsync(PropertyType? type, decimal? maxPrice);
    Task<IReadOnlyList<ListingDto>> GetByRealtorAsync(string realtorId);
    Task<ListingDto> CreateAsync(SaveListingDto dto);
    Task<ListingDto> UpdateAsync(string id, SaveListingDto dto);
    Task DeleteAsync(string id);

    // Бізнес-задача 1
    Task<ListingDto> PublishAsync(string id);

    // Бізнес-задача 2
    Task<IReadOnlyList<ViewingDto>> GetViewingsAsync(string id);
    Task<ViewingDto> ScheduleViewingAsync(string id, ScheduleViewingDto dto);
    Task<ListingDto> RecordFeedbackAsync(string id, int viewingId, ViewingFeedbackDto dto);
}

public interface IDealService
{
    Task<IReadOnlyList<DealDto>> GetAllAsync();
    Task<DealDto> GetByIdAsync(string id);
    Task<IReadOnlyList<DealDto>> GetByListingAsync(string listingId);
    Task<DealDto> CreateAsync(SaveDealDto dto);
    Task<DealDto> UpdateAsync(string id, SaveDealDto dto);
    Task DeleteAsync(string id);

    // Бізнес-задача 3
    Task<CloseDealResultDto> CloseAsync(string id);
}

public interface IAuthService
{
    Task<TokenResponseDto> RegisterAsync(RegisterDto dto);
    Task<TokenResponseDto> LoginAsync(LoginDto dto);
    Task<TokenResponseDto> RefreshAsync(string refreshToken);
    Task RevokeAsync(string userId);
    Task EnsureAdminAsync(string username, string password);
}
