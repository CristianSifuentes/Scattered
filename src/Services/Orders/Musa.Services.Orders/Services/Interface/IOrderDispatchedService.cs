namespace Musa.Services.Orders.Services;

public interface IOrderDispatchedService
{
    Task<Result<bool>> Execute(Guid orderId, CancellationToken cancellationToken = default(CancellationToken));
}
