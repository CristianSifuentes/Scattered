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

public class CreateOrderService : ICreateOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly ISerializer _serializer;
    private readonly IProductNameService _productNameService;

    public CreateOrderService(IOrderRepository orderRepository, ISerializer serializer,
        IProductNameService productNameService)
    {
        _orderRepository = orderRepository;
        _serializer = serializer;
        _productNameService = productNameService;
    }


    public async Task<Result<CreateOrderResponse>> Execute(CreateOrderRequest createOrder,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        return await CreateOrder(createOrder)
            .Async()
            //On a real scenario:
            //validate orders
            //validate fraud check
            // Outbox (paso 3.4b, D21): el mensaje se arma ANTES de guardar y viaja dentro del documento del evento, en la misma
            // escritura. Antes se guardaba y después se publicaba: con RabbitMQ caído, el pedido quedaba sin anunciar.
            .Bind(x => SaveOrderWithMessage(x, cancellationToken))
            .Map(x => new CreateOrderResponse(x.Id, $"order/getorderstatus/{x.Id}"));
    }

    private Result<OrderDetails> CreateOrder(CreateOrderRequest createOrder)
    {
        Guid createdOrderId = Guid.NewGuid();

        OrderDetails orderDetails = new OrderDetails(createdOrderId);
        // R-sin-datos-de-pago (D13): la petición todavía puede traer la tarjeta (el contrato HTTP no cambia, para no romper a
        // nadie), pero no se guarda en el evento ni viaja en ningún mensaje.
        orderDetails.Apply(new OrderCreated(createOrder.DeliveryDetails, PaymentInformation: null,
            createOrder.Products));

        return orderDetails;
    }

    private async Task<Result<OrderDetails>> SaveOrderWithMessage(OrderDetails orderDetails, CancellationToken cancellationToken)
    {
        Result<OrderResponse> respuesta = await MapToOrderResponse(orderDetails, cancellationToken);
        OutboxMessage mensaje = OutboxMessage.Domain(respuesta.Value, "order", _serializer);
        await _orderRepository.Save(orderDetails, mensaje.ToEventStoreEntry(), cancellationToken);
        return orderDetails;
    }

    private async Task<Result<OrderResponse>> MapToOrderResponse(OrderDetails orderDetails,
        CancellationToken cancellationToken)
    {
        var products = await orderDetails.Products
            .SelectAsync(async p => new ProductQuantityName(p.ProductId, p.Quantity,
                await _productNameService.GetProductName(p.ProductId, cancellationToken)));


        OrderResponse orderResponse = new OrderResponse(orderDetails.Id, orderDetails.Status.ToString(),
            orderDetails.Delivery, PaymentInformation: null, products.ToList());
        return orderResponse;
    }

}
