namespace Musa.Services.Catalog.Domain;

public record NewProduct(string ProductCode, string Name, int CategoryId, decimal Price, int Stock, string? Description);
