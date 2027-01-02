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

public interface IProductsReadStore
{
    Task<FullProductResponse> GetFullProduct(int id, CancellationToken cancellationToken = default(CancellationToken));

    Task<bool> UpsertProductViewDetails(int id, ProductDetails details,
        CancellationToken cancellationToken = default(CancellationToken));

    Task<bool> UpdateProductStock(int id, int stock,
        CancellationToken cancellationToken = default(CancellationToken));

    Task<bool> UpdateProductPrice(int id, decimal price,
        CancellationToken cancellationToken = default(CancellationToken));
}
