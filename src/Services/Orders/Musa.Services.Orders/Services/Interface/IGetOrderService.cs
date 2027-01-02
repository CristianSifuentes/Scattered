using Musa.Services.Orders.Dto;

namespace Musa.Services.Orders.Services;

public interface IGetOrderService
{
    Task<Result<OrderResponse>> Execute(Guid orderId, CancellationToken cancellationToken = default(CancellationToken));

    /// <summary>Only the status: no product names to resolve and no payment details in the response.</summary>
    Task<Result<OrderStatusResponse>> GetStatus(Guid orderId, CancellationToken cancellationToken = default(CancellationToken));
}
