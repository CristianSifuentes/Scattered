using static Musa.Shared.Discovery.DiscoveryServices;

namespace Musa.API.Public.Tienda;

/// <summary>Una ficha de Catalog.Api.Read: el producto con el nombre de su categoría ya incluido (D56).</summary>
public record FichaDeCatalogo(int ProductId, string ProductCode, string Name, int CategoryId, string CategoryName, decimal Price, int Stock, bool IsActive);
