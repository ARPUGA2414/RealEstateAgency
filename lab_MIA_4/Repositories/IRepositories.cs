using RealEstateAgency.Models;

namespace RealEstateAgency.Repositories;

/// <summary>Універсальний репозиторій (шаблон Repository) для документів MongoDB.</summary>
public interface IRepository<T> where T : class, IDocument
{
    Task<IReadOnlyList<T>> GetAllAsync();
    Task<T?> GetByIdAsync(string id);
    Task<T> CreateAsync(T entity);
    Task<bool> UpdateAsync(T entity);
    Task<bool> DeleteAsync(string id);
}

public interface IRealtorRepository : IRepository<Realtor>
{
    Task<Realtor?> GetByLicenseNumberAsync(string licenseNumber);
}

public interface IListingRepository : IRepository<PropertyListing>
{
    Task<IReadOnlyList<PropertyListing>> GetByRealtorIdAsync(string realtorId);
}

public interface IDealRepository : IRepository<SalesDeal>
{
    Task<IReadOnlyList<SalesDeal>> GetByListingIdAsync(string listingId);
    Task<SalesDeal?> GetByContractNumberAsync(string contractNumber);
}

public interface IUserRepository : IRepository<AppUser>
{
    Task<AppUser?> GetByUsernameAsync(string username);
    Task<AppUser?> GetByRefreshTokenHashAsync(string tokenHash);
}
