using Musa.Services.Products.Dtos;

namespace Musa.Services.Products.BusinessLogic.UseCases;

public interface ICreateProductDetails
{
    Task<CreateProductResponse> Execute(CreateProductRequest productRequest);
}
