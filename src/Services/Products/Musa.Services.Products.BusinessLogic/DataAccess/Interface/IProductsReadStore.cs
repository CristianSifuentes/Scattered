using Musa.Services.Products.Dtos;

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
