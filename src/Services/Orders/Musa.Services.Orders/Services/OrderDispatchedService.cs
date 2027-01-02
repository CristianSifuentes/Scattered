using Musa.Services.Orders.Aggregates;
using Musa.Services.Orders.Data;
using Musa.Services.Orders.Events;

namespace Musa.Services.Orders.Services;

public class OrderDispatchedService : IOrderDispatchedService
{
    private readonly IOrderRepository _orderRepository;

    public OrderDispatchedService(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }


    public async Task<Result<bool>> Execute(Guid orderId, CancellationToken cancellationToken = default(CancellationToken))
    {
        // GetByIdOrDefault, not GetById: an order that does not exist is a 404, not an exception (and a 500 with the stack trace).
        OrderDetails? orderDetails = await _orderRepository.GetByIdOrDefault(orderId, cancellationToken);
        if (orderDetails == null)
            return Result.NotFound<bool>($"Order {orderId} not found");
        orderDetails.Apply(new OrderDispatched());
        await _orderRepository.Save(orderDetails, cancellationToken);
        return true;
    }
}
