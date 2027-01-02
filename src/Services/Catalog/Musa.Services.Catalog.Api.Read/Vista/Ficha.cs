using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Musa.Contracts.Catalog;
using Musa.Shared.Databases.MongoDb;

namespace Musa.Services.Catalog.Api.Read;

/// <summary>Un producto tal como se enseña: un solo documento, con el nombre de su categoría ya incluido (D56).</summary>
public record Ficha([property: BsonId] int ProductId, string ProductCode, string Name, int CategoryId, string CategoryName,
    [property: BsonRepresentation(BsonType.Decimal128)] decimal Price, int Stock, string? Description, bool IsActive, long Version)
{
    public static Ficha De(ProductSnapshot p) => new(p.ProductId, p.ProductCode, p.Name, p.CategoryId, p.CategoryName, p.Price, p.Stock,
        p.Description, p.IsActive, p.Version);
}
