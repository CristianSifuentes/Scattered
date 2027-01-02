using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Customers;

/// <summary>Reglas puras de Customers (spec §4: emails únicos; nombres y ciudad obligatorios). Nunca se borra (spec §10).</summary>
public static class ReglasDeClientes
{
    public static Dictionary<string, string[]> Validar(CustomerInput c)
    {
        var e = new Dictionary<string, string[]>();
        Forma.Texto(e, "FirstName", c.FirstName, 60);
        Forma.Texto(e, "LastName", c.LastName, 60);
        Forma.Email(e, c.Email);
        Forma.Texto(e, "Phone", c.Phone, 20, obligatorio: false);
        Forma.Texto(e, "City", c.City, 60);
        Forma.Id(e, "CountryId", c.CountryId);
        Forma.Id(e, "CustomerTypeId", c.CustomerTypeId);
        return e;
    }
}
