namespace Musa.API.Public.Tienda;

// Lo que la tienda lee de cada servicio: solo los campos que usa.
public record ProductoDeCatalogo(int ProductId, string ProductCode, string Name, int CategoryId, decimal Price, int Stock, bool IsActive);
