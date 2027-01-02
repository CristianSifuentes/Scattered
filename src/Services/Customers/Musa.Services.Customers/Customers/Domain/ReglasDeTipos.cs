using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Customers;

/// <summary>Regla R-datos-de-tipo: nombre obligatorio y los largos de la base.</summary>
public static class ReglasDeTipos
{
    public static Dictionary<string, string[]> Validar(CustomerTypeInput t)
    {
        var e = new Dictionary<string, string[]>();
        Forma.Texto(e, "Name", t.Name, 30);
        Forma.Texto(e, "Description", t.Description, 255, obligatorio: false);
        return e;
    }
}
