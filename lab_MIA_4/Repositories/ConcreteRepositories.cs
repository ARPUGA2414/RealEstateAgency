using MongoDB.Driver;
using RealEstateAgency.Models;

namespace RealEstateAgency.Repositories;

public class RealtorRepository : MongoRepository<Realtor>, IRealtorRepository
{
    public RealtorRepository(IMongoDatabase db) : base(db, "realtors") { }

    public async Task<Realtor?> GetByLicenseNumberAsync(string licenseNumber) =>
        await Collection.Find(x => x.LicenseNumber == licenseNumber).FirstOrDefaultAsync();
}

public class ListingRepository : MongoRepository<PropertyListing>, IListingRepository
{
    public ListingRepository(IMongoDatabase db) : base(db, "listings") { }

    public async Task<IReadOnlyList<PropertyListing>> GetByRealtorIdAsync(string realtorId) =>
        await Collection.Find(x => x.RealtorId == realtorId).ToListAsync();
}

public class DealRepository : MongoRepository<SalesDeal>, IDealRepository
{
    public DealRepository(IMongoDatabase db) : base(db, "deals") { }

    public async Task<IReadOnlyList<SalesDeal>> GetByListingIdAsync(string listingId) =>
        await Collection.Find(x => x.PropertyListingId == listingId).ToListAsync();

    public async Task<SalesDeal?> GetByContractNumberAsync(string contractNumber) =>
        await Collection.Find(x => x.ContractNumber == contractNumber).FirstOrDefaultAsync();
}

public class UserRepository : MongoRepository<AppUser>, IUserRepository
{
    public UserRepository(IMongoDatabase db) : base(db, "users") { }

    public async Task<AppUser?> GetByUsernameAsync(string username) =>
        await Collection.Find(x => x.Username == username).FirstOrDefaultAsync();

    public async Task<AppUser?> GetByRefreshTokenHashAsync(string tokenHash) =>
        await Collection.Find(x => x.RefreshTokenHash == tokenHash).FirstOrDefaultAsync();
}
