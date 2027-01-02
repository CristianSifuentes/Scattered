using System.Text.RegularExpressions;
using Musa.Shared.EventSourcing;

namespace Musa.Services.Sales.Domain;

/// <summary>Lo que llega para crear un pedido. No trae total ni precios: los pone Sales (D16) con la foto de Catalog.</summary>
public record NuevoPedido(int CustomerId, int? BranchId, int? EmployeeId, Entrega? Delivery, List<LineaPedida> Lines, string? Notes);
