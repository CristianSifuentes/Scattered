using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Organization;

/// <summary>Reglas puras de Organization (spec §4: emails únicos; código de país ISO de 2 letras, único).</summary>
public static class ReglasDeOrganizacion
{
    public static Dictionary<string, string[]> Validar(CountryInput c)
    {
        var e = new Dictionary<string, string[]>();
        if (c.CountryCode is not { Length: 2 } codigo || !codigo.All(char.IsAsciiLetterUpper))
            e["CountryCode"] = ["El código de país son 2 letras mayúsculas (ISO 3166-1)."];
        Forma.Texto(e, "Name", c.Name, 60);
        Forma.Texto(e, "Continent", c.Continent, 40);
        return e;
    }

    public static Dictionary<string, string[]> Validar(BranchInput b)
    {
        var e = new Dictionary<string, string[]>();
        Forma.Texto(e, "Name", b.Name, 100);
        Forma.Texto(e, "City", b.City, 60);
        Forma.Texto(e, "Address", b.Address, 200);
        Forma.Id(e, "CountryId", b.CountryId);
        return e;
    }

    public static Dictionary<string, string[]> Validar(EmployeeInput x, DateOnly hoy)
    {
        var e = new Dictionary<string, string[]>();
        Forma.Texto(e, "FirstName", x.FirstName, 60);
        Forma.Texto(e, "LastName", x.LastName, 60);
        Forma.Email(e, x.Email);
        Forma.Texto(e, "JobTitle", x.JobTitle, 60);
        Forma.Id(e, "BranchId", x.BranchId);
        if (x.HireDate > hoy) e["HireDate"] = ["La fecha de ingreso no puede ser futura."];
        return e;
    }
}
