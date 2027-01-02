namespace Musa.API.Public.Tienda;

/// <summary>
/// R-coleccion (D38): la tienda enseña y vende solo las piezas de esta lista, la de su configuración. Todo lo demás, también lo
/// original de SQLDeep (D29), responde como si no existiera.
/// </summary>
public class Coleccion(IEnumerable<string> codigos, IEnumerable<string> paises)
{
    private readonly HashSet<string> _paises = new(paises, StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> _orden =
        codigos.Select((codigo, i) => (codigo, i)).ToDictionary(x => x.codigo, x => x.i, StringComparer.OrdinalIgnoreCase);

    public bool Contiene(string codigo) => _orden.ContainsKey(codigo);

    /// <summary>A dónde se envía: los países de la lista que sigan activos, por orden alfabético.</summary>
    public List<PaisDeEnvio> Envios(IEnumerable<PaisDeOrganizacion> todos) =>
        todos.Where(p => p.IsActive && _paises.Contains(p.CountryCode)).OrderBy(p => p.Name, StringComparer.Create(new("es"), ignoreCase: true))
            .Select(p => new PaisDeEnvio(p.CountryId, p.Name)).ToList();

    /// <summary>Las piezas a la venta, en el orden de la lista. Una retirada en Musa Web deja de verse.</summary>
    public List<Pieza> Elegir(IEnumerable<ProductoDeCatalogo> productos, IEnumerable<CategoriaDeCatalogo> categorias)
    {
        var nombres = categorias.ToDictionary(c => c.CategoryId, c => c.Name);
        return Elegir(productos.Select(p => new FichaDeCatalogo(p.ProductId, p.ProductCode, p.Name, p.CategoryId,
            nombres.GetValueOrDefault(p.CategoryId, ""), p.Price, p.Stock, p.IsActive)));
    }

    public List<Pieza> Elegir(IEnumerable<FichaDeCatalogo> fichas) =>
        fichas.Where(p => p.IsActive && Contiene(p.ProductCode)).OrderBy(p => _orden[p.ProductCode])
            .Select(p => new Pieza(p.ProductCode, p.Name, p.CategoryName, p.Price, p.Stock)).ToList();
}
