using System.Text.RegularExpressions;
using Musa.Shared.EventSourcing;

namespace Musa.Services.Sales.Domain;

/// <summary>Estados de Musa (D14). Cancelled y Failed son finales.</summary>
public static class Estado
{
    public const string Created = "Created", Paid = "Paid", Dispatched = "Dispatched", Completed = "Completed",
        Cancelled = "Cancelled", Failed = "Failed";
}
