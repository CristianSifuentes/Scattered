namespace Musa.Services.Orders.Services;

public interface IOrderDeliveredService
{
    Task<Result<bool>> Execute(Guid orderId, CancellationToken cancellationToken = default(CancellationToken));
}
