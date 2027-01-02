using Microsoft.EntityFrameworkCore;
using Musa.Shared.Communication.Outbox;

namespace Musa.Services.Catalog.Data;

/// <summary>
/// La base del contexto Catalog (musa_catalog, D3): las tablas en inglés de D19, con los datos e IDs de SQLDeep. El esquema
/// lo crea tools/sqlserver/contextos/catalog/01_esquema.sql; este DbContext solo lo usa (no hace migraciones).
/// </summary>
public class CatalogDb(DbContextOptions<CatalogDb> options) : DbContext(options), IOutboxStore
{
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<ReservationLine> ReservationLines => Set<ReservationLine>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockAdjustmentEntry> StockAdjustments => Set<StockAdjustmentEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(e => { e.ToTable("Categories"); e.HasKey(c => c.CategoryId); });
        modelBuilder.Entity<Product>(e =>
        {
            e.ToTable("Products");
            e.HasKey(p => p.ProductId);
            e.Property(p => p.Price).HasPrecision(10, 2);
        });
        modelBuilder.Entity<StockAdjustmentEntry>(e => { e.ToTable("StockAdjustments"); e.HasKey(a => a.StockAdjustmentId); });
        modelBuilder.Entity<OutboxMessage>(e => { e.ToTable("Outbox"); e.HasKey(m => m.Id); });
        modelBuilder.Entity<Reservation>(e => { e.ToTable("Reservations"); e.HasKey(r => r.OrderId); e.Property(r => r.OrderId).ValueGeneratedNever(); });
        modelBuilder.Entity<ReservationLine>(e =>
        {
            e.ToTable("ReservationLines");
            e.HasKey(l => new { l.OrderId, l.ProductId });
            e.Property(l => l.UnitPrice).HasPrecision(10, 2);
            // La FK de la base (FK_ReservationLines_Reservations): así EF inserta la reserva ANTES que sus líneas.
            e.HasOne<Reservation>().WithMany().HasForeignKey(l => l.OrderId);
            e.HasOne<Product>().WithMany().HasForeignKey(l => l.ProductId);
        });
    }

    // IOutboxStore (paso 4.2): lo que usa el relevo para publicar en musa.catalog.
    public async Task<IReadOnlyList<OutboxMessage>> Pending(int max, CancellationToken cancellationToken = default) =>
        await Outbox.AsNoTracking().Where(m => m.PublishedUtc == null).OrderBy(m => m.CreatedUtc).Take(max).ToListAsync(cancellationToken);

    public Task MarkPublished(string id, CancellationToken cancellationToken = default) =>
        Outbox.Where(m => m.Id == id).ExecuteUpdateAsync(s => s.SetProperty(m => m.PublishedUtc, DateTime.UtcNow), cancellationToken);

    public Task MarkFailedAttempt(string id, CancellationToken cancellationToken = default) =>
        Outbox.Where(m => m.Id == id).ExecuteUpdateAsync(s => s.SetProperty(m => m.Attempts, m => m.Attempts + 1), cancellationToken);
}
