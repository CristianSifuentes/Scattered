namespace Musa.Services.Catalog.Domain;

// Dominio de Catalog: reglas PURAS, sin base de datos ni red (estación 6: se prueban en milisegundos).
// Regla R-codigo-precio-stock (spec §4): código de producto obligatorio (y único: eso lo garantiza la base, UQ), nombre
// obligatorio, precio y stock ≥ 0; un ajuste de stock nunca deja un negativo y siempre lleva motivo.

/// <summary>Errores por campo, en la forma de ProblemDetails (ValidationProblem). Vacío = válido.</summary>
public static class Reglas
{
    public const int LargoCodigo = 20, LargoNombre = 120, LargoNombreCategoria = 60, LargoDescripcionCategoria = 255, LargoMotivo = 255;

    public static Dictionary<string, string[]> Validar(NewProduct p)
    {
        var e = Detalles(new ProductDetails(p.ProductCode, p.Name, p.CategoryId, p.Description));
        if (p.Price < 0) e["Price"] = ["El precio no puede ser negativo."];
        if (p.Stock < 0) e["Stock"] = ["El stock no puede ser negativo."];
        return e;
    }

    public static Dictionary<string, string[]> Detalles(ProductDetails p)
    {
        var e = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(p.ProductCode)) e["ProductCode"] = ["El código es obligatorio."];
        else if (p.ProductCode.Length > LargoCodigo) e["ProductCode"] = [$"El código tiene como máximo {LargoCodigo} caracteres."];
        if (string.IsNullOrWhiteSpace(p.Name)) e["Name"] = ["El nombre es obligatorio."];
        else if (p.Name.Length > LargoNombre) e["Name"] = [$"El nombre tiene como máximo {LargoNombre} caracteres."];
        if (p.CategoryId <= 0) e["CategoryId"] = ["La categoría es obligatoria."];
        return e;
    }

    public static Dictionary<string, string[]> Validar(NewPrice p) =>
        p.Price < 0 ? new() { ["Price"] = ["El precio no puede ser negativo."] } : new();

    /// <summary>El stock resultante nunca es negativo, y todo ajuste manual explica por qué (spec §5).</summary>
    public static Dictionary<string, string[]> Validar(StockAdjustment a, int stockActual)
    {
        var e = new Dictionary<string, string[]>();
        if (a.Delta == 0) e["Delta"] = ["Un ajuste de 0 no cambia nada."];
        if (stockActual + a.Delta < 0) e["Delta"] = [$"Dejaría el stock en {stockActual + a.Delta}: no puede ser negativo."];
        if (string.IsNullOrWhiteSpace(a.Reason)) e["Reason"] = ["Todo ajuste de stock lleva motivo."];
        else if (a.Reason.Trim().Length > LargoMotivo) e["Reason"] = [$"El motivo tiene como máximo {LargoMotivo} caracteres."];
        return e;
    }

    /// <summary>
    /// Regla R-maestro-retirado (D28): una categoría retirada no se acepta en un alta ni al cambiar la del producto. Si el
    /// producto ya la tenía (<paramref name="anterior"/>), sigue siendo válida. De la que no existe responde la FK.
    /// </summary>
    public static Dictionary<string, string[]> CategoriaUsable(int id, int? anterior, bool? activa) =>
        activa == false && anterior != id ? new() { ["CategoryId"] = [$"La categoría {id} está retirada: no se puede usar en algo nuevo."] } : new();

    public static Dictionary<string, string[]> Validar(NewCategory c)
    {
        var e = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(c.Name)) e["Name"] = ["El nombre es obligatorio."];
        else if (c.Name.Length > LargoNombreCategoria) e["Name"] = [$"El nombre tiene como máximo {LargoNombreCategoria} caracteres."];
        if (c.Description is { Length: > LargoDescripcionCategoria }) e["Description"] = [$"La descripción tiene como máximo {LargoDescripcionCategoria} caracteres."];
        return e;
    }
}
