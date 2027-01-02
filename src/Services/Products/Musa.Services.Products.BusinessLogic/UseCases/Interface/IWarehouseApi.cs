using Musa.Services.Products.BusinessLogic.DataAccess;
using Musa.Services.Products.Dtos;
using Musa.Shared.Communication.Outbox;
using Musa.Shared.Serialization;
using Musa.Shared.Discovery;

namespace Musa.Services.Products.BusinessLogic.UseCases;

public interface IWarehouseApi
{
    Task<bool> ModifySalesPrice(int id, decimal price)
    {
        return Task.FromResult(true);
    }
    
}
