using System.Text.RegularExpressions;
using Musa.Shared.EventSourcing;

namespace Musa.Services.Sales.Domain;

/// <summary>El pedido de Musa, con event sourcing (D7). El estado se deriva de sus eventos.</summary>
public class Order : Aggregate, IApply<OrderCreated>, IApply<OrderPaid>, IApply<OrderDispatched>, IApply<OrderCompleted>,
    IApply<OrderCancelled>, IApply<OrderFailed>
{
    public int OrderId { get; private set; }
    public int CustomerId { get; private set; }
    public int? BranchId { get; private set; }
    public int? EmployeeId { get; private set; }
    public DateTime OrderDate { get; private set; }
    public string Status { get; private set; } = "";
    public decimal Total { get; private set; }
    public string? Notes { get; private set; }
    public Entrega? Delivery { get; private set; }
    public List<Linea> Lines { get; private set; } = [];
    public string? TrackingNumber { get; private set; }
    /// <summary>El motivo de una cancelación o un fallo.</summary>
    public string? Reason { get; private set; }

    public Order(Guid id) : base(id) { }

    /// <summary>Crea el pedido: total = suma de líneas (D16) y notas sin tarjetas (D13). Valida antes quien llama.</summary>
    public static Order Crear(int orderId, NuevoPedido p, List<Linea> lineas, DateTime ahoraUtc)
    {
        var pedido = new Order(IdDePedido.AGuid(orderId));
        var fecha = new DateTime(ahoraUtc.Ticks - ahoraUtc.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);   // DATETIME2(0)
        pedido.Apply(new OrderCreated(orderId, p.CustomerId, p.BranchId, p.EmployeeId, fecha, lineas, ReglasDePedido.Total(lineas),
            p.Delivery, Tarjetas.Limpiar(p.Notes)));
        return pedido;
    }

    public const int LargoGuia = 50, LargoMotivo = 500;

    // Las transiciones (paso 6.3). Cada una devuelve el error de regla, o null si el evento se aplicó. «409» = transición
    // inválida (R-estados-en-orden); «400» = dato que falta (R-despachar-con-guia).
    public (int Estado, string Error)? Pagar(DateTime ahora) => Pasar(Estado.Paid, () => Apply(new OrderPaid(ahora)));

    public (int Estado, string Error)? Despachar(string? guia, DateTime ahora)
    {
        if (string.IsNullOrWhiteSpace(guia) || guia.Trim().Length > LargoGuia)
            return (400, $"Despachar exige el número de guía (hasta {LargoGuia} caracteres).");
        return Pasar(Estado.Dispatched, () => Apply(new OrderDispatched(ahora, guia.Trim())));
    }

    public (int Estado, string Error)? Completar(DateTime ahora) => Pasar(Estado.Completed, () => Apply(new OrderCompleted(ahora)));

    /// <summary>R-cancelar-antes-de-despacho: solo desde Created o Paid. El stock lo devuelve Catalog con el evento (6.4).</summary>
    public (int Estado, string Error)? Cancelar(string? motivo, DateTime ahora)
    {
        string texto = string.IsNullOrWhiteSpace(motivo) ? "Cancelado por el operador" : Tarjetas.Limpiar(motivo.Trim())!;
        if (texto.Length > LargoMotivo) return (400, $"El motivo tiene como máximo {LargoMotivo} caracteres.");
        return Pasar(Estado.Cancelled, () => Apply(new OrderCancelled(ahora, texto)));
    }

    public (int Estado, string Error)? Fallar(string motivo, DateTime ahora) => Pasar(Estado.Failed, () => Apply(new OrderFailed(ahora, motivo)));

    private (int Estado, string Error)? Pasar(string hacia, Action aplicar)
    {
        if (!ReglasDePedido.PuedePasar(Status, hacia)) return (409, $"El pedido {OrderId} está {Status}: no puede pasar a {hacia}.");
        aplicar();
        return null;
    }

    public void Apply(OrderCreated ev)
    {
        (OrderId, CustomerId, BranchId, EmployeeId, OrderDate) = (ev.OrderId, ev.CustomerId, ev.BranchId, ev.EmployeeId, ev.OrderDate);
        (Lines, Total, Delivery, Notes, Status) = (ev.Lines, ev.Total, ev.Delivery, ev.Notes, Estado.Created);
        ApplyChange(ev);
    }

    public void Apply(OrderPaid ev) { Status = Estado.Paid; ApplyChange(ev); }
    public void Apply(OrderDispatched ev) { Status = Estado.Dispatched; TrackingNumber = ev.TrackingNumber; ApplyChange(ev); }
    public void Apply(OrderCompleted ev) { Status = Estado.Completed; ApplyChange(ev); }
    public void Apply(OrderCancelled ev) { Status = Estado.Cancelled; Reason = ev.Reason; ApplyChange(ev); }
    public void Apply(OrderFailed ev) { Status = Estado.Failed; Reason = ev.Reason; ApplyChange(ev); }
}
