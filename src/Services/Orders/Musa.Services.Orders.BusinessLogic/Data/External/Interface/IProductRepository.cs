namespace Musa.Services.Orders.BusinessLogic.Data.External;

public interface IProductRepository
{
    Task<string?> GetProductName(int id, CancellationToken cancellationToken = default(CancellationToken));

    Task<bool> UpsertProductName(int id, string name, CancellationToken cancellationToken = default(CancellationToken));
}
