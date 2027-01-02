using Musa.Services.Products.Dtos;
using Microsoft.EntityFrameworkCore;
using Musa.Shared.Communication.Outbox;

namespace Musa.Services.Products.BusinessLogic.DataAccess;

public interface IProductsWriteStore
{
    /// <summary>Actualiza el producto y guarda su mensaje en el outbox, en la MISMA transacción (paso 3.4).</summary>
    Task UpdateProduct(int id, ProductDetails details, OutboxMessage mensaje);

    /// <summary>Crea el producto y guarda su mensaje (que necesita el Id generado) en el outbox, en la MISMA transacción.</summary>
    Task<int> CreateRecord(ProductDetails details, Func<int, OutboxMessage> mensaje);
}
