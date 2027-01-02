using System.Text.RegularExpressions;
using Musa.Shared.EventSourcing;

namespace Musa.Services.Sales.Domain;

public record OrderCancelled(DateTime OccurredOn, string Reason);
