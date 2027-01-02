using Musa.Shared.Discovery;
using Musa.Shared.Secrets;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace Musa.Shared.Databases.MongoDb;

public class MongoDbConnectionProvider : IMongoDbConnectionProvider
{
    /// <summary>Clave de la caché compartida por el proceso (D26): el proveedor sigue Scoped, la cadena no.</summary>
    public const string ClaveCache = "mongodb";

    private readonly ISecretManager _secretManager;
    private readonly IServiceDiscovery _serviceDiscovery;
    private readonly CadenaDeConexionEnCache _cache;

    private MongoUrl? MongoUrl { get; set; }
    private string? MongoConnectionString { get; set; }

    public MongoDbConnectionProvider(ISecretManager secretManager, IServiceDiscovery serviceDiscovery,
        [FromKeyedServices(ClaveCache)] CadenaDeConexionEnCache cache)
    {
        _secretManager = secretManager;
        _serviceDiscovery = serviceDiscovery;
        _cache = cache;
    }


    public MongoUrl GetMongoUrl()
    {
        if (MongoUrl is not null)
            return MongoUrl;

        // Antes, cada scope (cada petición a Sales) leía Vault: 2 820 lecturas por corrida del escenario C1 (D26).
        MongoConnectionString = _cache.Obtener(RetrieveMongoUrl).GetAwaiter().GetResult();
        MongoUrl = new MongoUrl(MongoConnectionString);

        return MongoUrl;
    }

    public string GetMongoConnectionString()
    {
        if (MongoConnectionString is null)
            GetMongoUrl();

        return MongoConnectionString ?? throw new Exception("Mongo connection string cannot be retrieved");
    }

    private async Task<string> RetrieveMongoUrl()
    {
        DiscoveryData mongoData = await _serviceDiscovery.GetDiscoveryData(DiscoveryServices.MongoDb);
        MongoDbCredentials credentials = await _secretManager.Get<MongoDbCredentials>("mongodb");

        return $"mongodb://{credentials.username}:{credentials.password}@{mongoData.Server}:{mongoData.Port}";
    }


    private record MongoDbCredentials
    {
        public string username { get; init; } = null!;
        public string password { get; init; } = null!;
    }
}
