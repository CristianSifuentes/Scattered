using Musa.Services.Products.BusinessLogic.DataAccess;
using Musa.Services.Products.Dtos;
using Musa.Shared.Communication.Outbox;
using Musa.Shared.Serialization;
using Musa.Shared.Discovery;

namespace Musa.Services.Products.BusinessLogic.UseCases;

//The following two interfaces represent the two services that our product creation depends on.
//Note: we will see sagas in the future.
public interface IStockApi
{
    Task<bool> AddStockToProduct(int id, int stock)
    {
        return Task.FromResult(true);
    }
}
