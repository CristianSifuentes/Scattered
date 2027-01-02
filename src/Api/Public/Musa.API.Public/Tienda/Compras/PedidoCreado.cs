namespace Musa.API.Public.Tienda;

public record PedidoCreado(int OrderId, string Status, decimal Total, string Signature);
