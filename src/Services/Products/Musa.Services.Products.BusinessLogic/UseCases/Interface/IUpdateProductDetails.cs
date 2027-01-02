using Musa.Services.Products.BusinessLogic.DataAccess;
using Musa.Services.Products.Dtos;
using Musa.Shared.Communication.Outbox;
using Musa.Shared.Serialization;

namespace Musa.Services.Products.BusinessLogic.UseCases;

public interface IUpdateProductDetails
{
    Task<bool> Execute(int id, ProductDetails productDetails);
}
