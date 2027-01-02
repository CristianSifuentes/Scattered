using Musa.Services.Products.BusinessLogic.DataAccess;
using Musa.Services.Products.Dtos;
using Musa.Shared.Communication.Outbox;
using Musa.Shared.Serialization;

namespace Musa.Services.Products.BusinessLogic.UseCases;

public class UpdateProductDetails : IUpdateProductDetails
{
    private readonly IProductsWriteStore _writeStore;
    private readonly ISerializer _serializer;

    public UpdateProductDetails(IProductsWriteStore writeStore, ISerializer serializer)
    {
        _writeStore = writeStore;
        _serializer = serializer;
    }

    public async Task<bool> Execute(int id, ProductDetails productDetails)
    {
        // Cambio y mensaje en una transacción (outbox, paso 3.4).
        await _writeStore.UpdateProduct(id, productDetails,
            OutboxMessage.Domain(new ProductUpdated(id, productDetails), "internal", _serializer));

        return true;
    }
}
