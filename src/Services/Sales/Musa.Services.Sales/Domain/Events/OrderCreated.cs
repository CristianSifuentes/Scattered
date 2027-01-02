using System.Text.RegularExpressions;
using Musa.Shared.EventSourcing;

namespace Musa.Services.Sales.Domain;

// Eventos INTERNOS del event store de Sales (anexo: «Event store de Sales», v2). No son los contratos de integración.
public record OrderCreated(int OrderId, int CustomerId, int? BranchId, int? EmployeeId, DateTime OrderDate, List<Linea> Lines,
    decimal Total, Entrega? Delivery, string? Notes);
