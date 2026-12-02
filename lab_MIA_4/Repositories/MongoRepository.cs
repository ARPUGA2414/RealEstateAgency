using MongoDB.Bson;
using MongoDB.Driver;
using RealEstateAgency.Models;

namespace RealEstateAgency.Repositories;

/// <summary>Базова реалізація CRUD поверх колекції MongoDB.</summary>
public abstract class MongoRepository<T> : IRepository<T> where T : class, IDocument
{
    protected readonly IMongoCollection<T> Collection;

    protected MongoRepository(IMongoDatabase database, string collectionName)
    {
        Collection = database.GetCollection<T>(collectionName);
    }

    private static FilterDefinition<T> ById(string id) =>
        Builders<T>.Filter.Eq("_id", ObjectId.Parse(id));

    public async Task<IReadOnlyList<T>> GetAllAsync() =>
        await Collection.Find(FilterDefinition<T>.Empty).ToListAsync();

    public async Task<T?> GetByIdAsync(string id)
    {
        // Некоректний ObjectId трактуємо як "не знайдено", а не як помилку сервера
        if (!ObjectId.TryParse(id, out _)) return null;
        return await Collection.Find(ById(id)).FirstOrDefaultAsync();
    }

    public async Task<T> CreateAsync(T entity)
    {
        // Id (ObjectId) генерується драйвером і записується в entity.Id
        await Collection.InsertOneAsync(entity);
        return entity;
    }

    public async Task<bool> UpdateAsync(T entity)
    {
        var result = await Collection.ReplaceOneAsync(ById(entity.Id!), entity);
        return result.MatchedCount > 0;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _)) return false;
        var result = await Collection.DeleteOneAsync(ById(id));
        return result.DeletedCount > 0;
    }
}
