using Musa.Services.Products.Dtos;
using Musa.Shared.Databases.MongoDb;
using Microsoft.Extensions.Options;
using System.Globalization;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace Musa.Services.Products.BusinessLogic.DataAccess;

public class ProductsReadStore : IProductsReadStore
{
    private readonly MongoClient _mongoClient;
    private const string CollectionName = "Products";
    private readonly IMongoDatabase _mongoDatabase;

    public ProductsReadStore(IMongoDbConnectionProvider mongoDbConnectionProvider,
        IOptions<DatabaseConfiguration> databaseConfiguration)
    {
        _mongoClient = new MongoClient(mongoDbConnectionProvider.GetMongoUrl());
        _mongoDatabase = _mongoClient.GetDatabase(databaseConfiguration.Value.DatabaseName);
    }

    public async Task<FullProductResponse> GetFullProduct(int id,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        IMongoCollection<FullProductResponseEntity>
            collection = _mongoDatabase.GetCollection<FullProductResponseEntity>(CollectionName);
        FilterDefinition<FullProductResponseEntity> filter = Builders<FullProductResponseEntity>.Filter.Eq("Id", id);
        FullProductResponseEntity entity = await collection.Find(filter).SingleOrDefaultAsync(cancellationToken);
        return entity.ToFullProductResponse();
    }

    public async Task<bool> UpsertProductViewDetails(int id, ProductDetails details,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        IMongoCollection<FullProductResponseEntity>
            collection = _mongoDatabase.GetCollection<FullProductResponseEntity>(CollectionName);

        FilterDefinition<FullProductResponseEntity> filter = Builders<FullProductResponseEntity>.Filter.Eq("Id", id);

        FullProductResponseEntity? entity = await collection.Find(filter).FirstOrDefaultAsync(cancellationToken);

        // Stock and price start at 0 only for a NEW product (creation writes them right after).
        // Updating the details of an existing product used to reset them to 0 too.
        entity ??= new FullProductResponseEntity { Id = id, Stock = 0, Price = 0 };
        entity.Details = details;

        var replaceOne = await collection.ReplaceOneAsync(filter,
            entity,
            new ReplaceOptions()
            {
                IsUpsert = true
            }, cancellationToken);

        return replaceOne.IsAcknowledged;
    }

    public async Task<bool> UpdateProductStock(int id, int stock,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        IMongoCollection<FullProductResponseEntity>
            collection = _mongoDatabase.GetCollection<FullProductResponseEntity>(CollectionName);

        FilterDefinition<FullProductResponseEntity> filter = Builders<FullProductResponseEntity>.Filter.Eq("Id", id);

        FullProductResponseEntity entity =
            await collection.Find(filter).FirstOrDefaultAsync(cancellationToken);


        entity.Stock = stock;
        var replaceOne = await collection.ReplaceOneAsync(filter,
            entity,
            new ReplaceOptions()
            {
            }, cancellationToken);

        return replaceOne.IsAcknowledged;
    }

    public async Task<bool> UpdateProductPrice(int id, decimal price,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        IMongoCollection<FullProductResponseEntity>
            collection = _mongoDatabase.GetCollection<FullProductResponseEntity>(CollectionName);

        FilterDefinition<FullProductResponseEntity> filter = Builders<FullProductResponseEntity>.Filter.Eq("Id", id);

        FullProductResponseEntity entity =
                await collection.Find(filter).FirstOrDefaultAsync(cancellationToken)
            ;


        entity.Price = price;
        var replaceOne = await collection.ReplaceOneAsync(filter,
            entity,
            new ReplaceOptions()
            {
            }, cancellationToken);

        return replaceOne.IsAcknowledged;
    }


    private class FullProductResponseEntity
    {
        [BsonId] public ObjectId _id { get; set; }
        public int? Id { get; set; }
        public ProductDetails? Details { get; set; }
        public int Stock { get; set; }
        // Money is a decimal: stored as a double, 219.99 was read back as 219.99000000000000909… and 19.95 as 19.9499999…
        [BsonSerializer(typeof(PrecioSerializer))]
        public decimal Price { get; set; }

        public FullProductResponseEntity()
        {
            _id = ObjectId.GenerateNewId();
        }

        public FullProductResponse ToFullProductResponse()
        {
            return new FullProductResponse((int)Id!, Details!, Stock, Price);
        }
    }

    /// <summary>
    /// Writes the price as Decimal128 (exact). Reads Decimal128 and also the documents saved before as a double, converting
    /// them through their shortest round-trip text ("R"): 219.99 stays 219.99 instead of the double's exact binary value.
    /// An old document becomes Decimal128 the next time it is rewritten.
    /// </summary>
    private sealed class PrecioSerializer : SerializerBase<decimal>
    {
        public override decimal Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
        {
            var reader = context.Reader;
            return reader.GetCurrentBsonType() switch
            {
                BsonType.Decimal128 => (decimal)reader.ReadDecimal128(),
                BsonType.Double => decimal.Parse(reader.ReadDouble().ToString("R", CultureInfo.InvariantCulture),
                                                 NumberStyles.Float, CultureInfo.InvariantCulture),
                BsonType.Int32 => reader.ReadInt32(),
                BsonType.Int64 => reader.ReadInt64(),
                var otro => throw new FormatException($"Price cannot be read from a BSON {otro}."),
            };
        }

        public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, decimal value) =>
            context.Writer.WriteDecimal128(new Decimal128(value));
    }
}
