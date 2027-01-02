using MongoDB.Driver;

namespace Musa.Shared.Databases.MongoDb;

public interface IMongoDbConnectionProvider
{
    MongoUrl GetMongoUrl();
    string GetMongoConnectionString();
}
