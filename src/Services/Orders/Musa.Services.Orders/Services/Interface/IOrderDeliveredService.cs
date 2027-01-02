using Musa.Services.Orders.Aggregates;
using Musa.Services.Orders.Data;
using Musa.Services.Orders.Events;

namespace Musa.Services.Orders.Services;

public interface IOrderDeliveredService
{
    Task<Result<bool>> Execute(Guid orderId, CancellationToken cancellationToken = default(CancellationToken));
}
