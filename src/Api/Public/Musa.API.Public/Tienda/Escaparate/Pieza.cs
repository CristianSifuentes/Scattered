namespace Musa.API.Public.Tienda;

/// <summary>Una pieza tal como la ve un comprador. La ficha y la imagen las pone musa-online, por código (D40).</summary>
public record Pieza(string Code, string Name, string Category, decimal Price, int Stock);
