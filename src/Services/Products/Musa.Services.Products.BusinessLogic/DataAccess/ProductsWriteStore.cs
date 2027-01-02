using Musa.Services.Products.Dtos;
using Microsoft.EntityFrameworkCore;
using Musa.Shared.Communication.Outbox;

namespace Musa.Services.Products.BusinessLogic.DataAccess;

/// <summary>
/// Escritura de Products en MySQL, con su outbox (D6, paso 3.4): el cambio y el mensaje que lo anuncia se guardan juntos o no
/// se guarda ninguno. Antes se guardaba y DESPUÉS se publicaba: con RabbitMQ caído, el producto quedaba guardado, la petición
/// fallaba y el mensaje se perdía. El relevo (OutboxRelay) publica lo pendiente cuando RabbitMQ está disponible.
/// </summary>
public class ProductsWriteStore : DbContext, IProductsWriteStore, IOutboxStore
{
    private DbSet<ProductDetailEntity> Products { get; set; } = null!;
    private DbSet<OutboxMessage> Outbox { get; set; } = null!;

    public ProductsWriteStore(DbContextOptions<ProductsWriteStore> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutboxMessage>(e =>
        {
            e.ToTable("Outbox");
            e.HasKey(m => m.Id);
        });
    }

    /// <summary>Crea la tabla Outbox si no existe (bases creadas antes del paso 3.4). Idempotente.</summary>
    public Task EnsureOutboxTable() => Database.ExecuteSqlRawAsync(
        """
        CREATE TABLE IF NOT EXISTS `Outbox` (
            `Id`           VARCHAR(64)  NOT NULL,
            `MessageType`  VARCHAR(512) NOT NULL,
            `Payload`      LONGTEXT     NOT NULL,
            `RoutingKey`   VARCHAR(100) NULL,
            `CreatedUtc`   DATETIME(6)  NOT NULL,
            `PublishedUtc` DATETIME(6)  NULL,
            `Attempts`     INT          NOT NULL DEFAULT 0,
            PRIMARY KEY (`Id`),
            INDEX `IX_Outbox_Pendientes` (`PublishedUtc`, `CreatedUtc`)
        )
        """);

    public async Task UpdateProduct(int id, ProductDetails details, OutboxMessage mensaje)
    {
        await using var transaccion = await Database.BeginTransactionAsync();
        var product = await Products.SingleAsync(a => a.Id == id);
        product.Description = details.Description;
        product.Name = details.Name;
        Outbox.Add(mensaje);
        await SaveChangesAsync();
        await transaccion.CommitAsync();
    }

    public async Task<int> CreateRecord(ProductDetails details, Func<int, OutboxMessage> mensaje)
    {
        await using var transaccion = await Database.BeginTransactionAsync();
        ProductDetailEntity newProduct = new ProductDetailEntity()
        {
            Description = details.Description,
            Name = details.Name
        };
        var result = await Products.AddAsync(newProduct);
        await SaveChangesAsync();   // MySQL asigna el Id…
        int id = result.Entity.Id ?? throw new ApplicationException("the record has not been inserted in the db");

        Outbox.Add(mensaje(id));    // …que el mensaje necesita
        await SaveChangesAsync();
        await transaccion.CommitAsync();
        return id;
    }

    // IOutboxStore: lo que usa el relevo.
    public async Task<IReadOnlyList<OutboxMessage>> Pending(int max, CancellationToken cancellationToken = default) =>
        await Outbox.AsNoTracking().Where(m => m.PublishedUtc == null).OrderBy(m => m.CreatedUtc).Take(max)
            .ToListAsync(cancellationToken);

    public Task MarkPublished(string id, CancellationToken cancellationToken = default) =>
        Outbox.Where(m => m.Id == id).ExecuteUpdateAsync(s => s.SetProperty(m => m.PublishedUtc, DateTime.UtcNow), cancellationToken);

    public Task MarkFailedAttempt(string id, CancellationToken cancellationToken = default) =>
        Outbox.Where(m => m.Id == id).ExecuteUpdateAsync(s => s.SetProperty(m => m.Attempts, m => m.Attempts + 1), cancellationToken);


    private class ProductDetailEntity
    {
        public int? Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
    }

}
