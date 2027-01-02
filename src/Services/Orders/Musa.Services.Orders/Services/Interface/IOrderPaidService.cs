namespace Musa.Services.Orders.Services;

public interface IOrderPaidService
{
    Task<Result<bool>> Execute(Guid orderId, CancellationToken cancellationToken = default(CancellationToken));
}
