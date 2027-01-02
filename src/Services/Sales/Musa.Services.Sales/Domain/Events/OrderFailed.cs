using System.Text.RegularExpressions;
using Musa.Shared.EventSourcing;

namespace Musa.Services.Sales.Domain;

public record OrderFailed(DateTime OccurredOn, string Reason);
