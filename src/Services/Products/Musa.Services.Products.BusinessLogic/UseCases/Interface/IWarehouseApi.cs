namespace Musa.Services.Products.BusinessLogic.UseCases;

public interface IWarehouseApi
{
    Task<bool> ModifySalesPrice(int id, decimal price)
    {
        return Task.FromResult(true);
    }
    
}
