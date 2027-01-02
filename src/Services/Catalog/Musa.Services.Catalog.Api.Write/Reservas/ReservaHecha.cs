using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Musa.Contracts.Catalog;
using Musa.Services.Catalog.Data;
using Musa.Services.Catalog.Domain;

namespace Musa.Services.Catalog;

public record ReservaHecha(int OrderId, string Status, DateTime ExpiresUtc, IReadOnlyList<LineaReservada> Lines);
