using Musa.Shared.Discovery;
using Musa.Shared.Secrets;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace Musa.Shared.Databases.MongoDb;

public interface IMongoDbConnectionProvider
{
    MongoUrl GetMongoUrl();
    string GetMongoConnectionString();
}
