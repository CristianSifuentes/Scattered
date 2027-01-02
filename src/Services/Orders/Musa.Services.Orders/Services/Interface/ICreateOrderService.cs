using System.Net;
using Musa.Services.Orders.Aggregates;
using Musa.Services.Orders.BusinessLogic.Services.External;
using Musa.Services.Orders.Data;
using Musa.Services.Orders.Dto;
using Musa.Services.Orders.Events;
using Musa.Shared.Communication.Outbox;
using Musa.Shared.Serialization;
using Musa.Shared.Setup.Extensions;
using Musa.Shared.Setup.Services;

namespace Musa.Services.Orders.Services;

public interface ICreateOrderService
{
    Task<Result<CreateOrderResponse>> Execute(CreateOrderRequest createOrder,
        CancellationToken cancellationToken = default(CancellationToken));
}
