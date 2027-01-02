using Musa.Services.Orders.Aggregates;
using Musa.Services.Orders.BusinessLogic.Services.External;
using Musa.Services.Orders.Data;
using Musa.Services.Orders.Dto;
using Musa.Shared.Setup.Extensions;

namespace Musa.Services.Orders.Services;

public interface IGetOrderService
{
    Task<Result<OrderResponse>> Execute(Guid orderId, CancellationToken cancellationToken = default(CancellationToken));

    /// <summary>Only the status: no product names to resolve and no payment details in the response.</summary>
    Task<Result<OrderStatusResponse>> GetStatus(Guid orderId, CancellationToken cancellationToken = default(CancellationToken));
}
