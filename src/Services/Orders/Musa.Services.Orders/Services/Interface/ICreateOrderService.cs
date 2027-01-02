using Musa.Services.Orders.Dto;

namespace Musa.Services.Orders.Services;

public interface ICreateOrderService
{
    Task<Result<CreateOrderResponse>> Execute(CreateOrderRequest createOrder,
        CancellationToken cancellationToken = default(CancellationToken));
}
