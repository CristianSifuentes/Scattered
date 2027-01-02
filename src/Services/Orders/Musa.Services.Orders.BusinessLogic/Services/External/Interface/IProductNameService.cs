using System.Net.Http.Json;
using Musa.Services.Orders.BusinessLogic.Data.External;
using Musa.Services.Products.Dtos;
using Musa.Shared.Discovery;
using Microsoft.Extensions.Caching.Distributed;

namespace Musa.Services.Orders.BusinessLogic.Services.External;

public interface IProductNameService
{
    Task<string> GetProductName(int id, CancellationToken cancellationToken = default(CancellationToken));
    Task SetProductName(int id, string name, CancellationToken cancellationToken = default(CancellationToken));
}
