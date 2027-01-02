using Musa.Services.Products.BusinessLogic.DataAccess;
using Musa.Services.Products.Dtos;
using Musa.Shared.Communication.Outbox;
using Musa.Shared.Serialization;
using Musa.Shared.Discovery;

namespace Musa.Services.Products.BusinessLogic.UseCases;

public class CreateProductDetails : ICreateProductDetails
{
    private readonly IProductsWriteStore _writeStore;
    private readonly ISerializer _serializer;
    private readonly IServiceDiscovery _discovery;
    private readonly IStockApi _stockApi;
    private readonly IWarehouseApi _warehouseApi;

    public CreateProductDetails(IProductsWriteStore writeStore, ISerializer serializer, IServiceDiscovery discovery, IStockApi stockApi, IWarehouseApi warehouseApi)
    {
        _writeStore = writeStore;
        _serializer = serializer;
        _discovery = discovery;
        _stockApi = stockApi;
        _warehouseApi = warehouseApi;
    }
    
    
    public async Task<CreateProductResponse> Execute(CreateProductRequest productRequest)
    {
       // Producto y mensaje en una transacción (outbox, paso 3.4): el relevo publica ProductCreated cuando RabbitMQ esté.
       int productId = await _writeStore.CreateRecord(productRequest.Details,
           id => OutboxMessage.Domain(new ProductCreated(id, productRequest), "internal", _serializer));

       await _stockApi.AddStockToProduct(productId, productRequest.Stock);

       await _warehouseApi.ModifySalesPrice(productId, productRequest.Price);
        
        
        string getUrl = await _discovery.GetFullAddress(DiscoveryServices.Microservices.ProductsApi.ApiRead);

        return new CreateProductResponse($"{getUrl}/product/{productId}");
    }
}
