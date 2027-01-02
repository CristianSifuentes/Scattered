using System.Text.RegularExpressions;
using Musa.Shared.EventSourcing;

namespace Musa.Services.Sales.Domain;

public record Linea(int OrderLineId, int ProductId, int Quantity, decimal UnitPrice);
