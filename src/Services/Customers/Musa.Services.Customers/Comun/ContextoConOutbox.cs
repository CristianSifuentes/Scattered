using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Musa.Shared.Communication.Outbox;

namespace Musa.Services.Customers;

/// <summary>
/// La base de un contexto con outbox (D6). Este proceso aloja dos contextos (D20), cada uno con SU base, SU usuario y SU
/// outbox; lo único que comparten es el proceso. Nada de un contexto usa el DbContext del otro.
/// </summary>
public abstract class ContextoConOutbox(DbContextOptions options) : DbContext(options), IOutboxStore
{
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<OutboxMessage>(e => { e.ToTable("Outbox"); e.HasKey(m => m.Id); });

    public async Task<IReadOnlyList<OutboxMessage>> Pending(int max, CancellationToken cancellationToken = default) =>
        await Outbox.AsNoTracking().Where(m => m.PublishedUtc == null).OrderBy(m => m.CreatedUtc).Take(max).ToListAsync(cancellationToken);

    public Task MarkPublished(string id, CancellationToken cancellationToken = default) =>
        Outbox.Where(m => m.Id == id).ExecuteUpdateAsync(s => s.SetProperty(m => m.PublishedUtc, DateTime.UtcNow), cancellationToken);

    public Task MarkFailedAttempt(string id, CancellationToken cancellationToken = default) =>
        Outbox.Where(m => m.Id == id).ExecuteUpdateAsync(s => s.SetProperty(m => m.Attempts, m => m.Attempts + 1), cancellationToken);

    /// <summary>Anota en el outbox el evento de integración, con la clave del anexo «Name.vVersion».</summary>
    public void Anunciar<T>(T evento, ISerializer serializer) where T : notnull =>
        Outbox.Add(OutboxMessage.Integration(evento, $"{typeof(T).Name}.v{ContractVersionAttribute.Of(typeof(T))}", serializer));

    /// <summary>
    /// Una escritura: el cambio y su evento en UNA transacción, dentro de la execution strategy (reintentos de SQL Server).
    /// Errores de la base a ProblemDetails: único repetido → 409; referencia inexistente → 400.
    /// </summary>
    public async Task<IResult> EnTransaccion(Func<Task<IResult>> trabajo, string queEsUnico)
    {
        try
        {
            return await Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                ChangeTracker.Clear();
                await using var transaccion = await Database.BeginTransactionAsync();
                IResult resultado = await trabajo();
                await transaccion.CommitAsync();
                return resultado;
            });
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2627 or 2601 })
        {
            return Results.Problem(statusCode: 409, title: $"Ya existe: {queEsUnico} es único.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            return Results.Problem(statusCode: 400, title: "Una referencia no existe (tipo, país o sucursal).");
        }
    }

    public static IResult NoExiste(string que, int id) => Results.Problem(statusCode: 404, title: $"No existe {que} {id}");
}
