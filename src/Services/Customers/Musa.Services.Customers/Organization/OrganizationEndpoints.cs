using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Organization;

public static class OrganizationEndpoints
{
    private const string Base = "/api/organization";

    public static void MapOrganization(this WebApplication app)
    {
        app.MapGet($"{Base}/countries", async (OrganizationDb db) => await db.Countries.AsNoTracking().OrderBy(c => c.CountryId).ToListAsync());
        app.MapGet($"{Base}/branches", async (OrganizationDb db) => await db.Branches.AsNoTracking().OrderBy(b => b.BranchId).ToListAsync());
        app.MapGet($"{Base}/employees", async (OrganizationDb db) => await db.Employees.AsNoTracking().OrderBy(x => x.EmployeeId).ToListAsync());

        app.MapPost($"{Base}/countries", (CountryInput i, OrganizationDb db, ISerializer s) =>
            Escribir(db, ReglasDeOrganizacion.Validar(i), "el código de país", async () =>
            {
                var c = new Country();
                Copiar(i, c);
                db.Countries.Add(c);
                await db.SaveChangesAsync();
                db.Anunciar(new CountryCreated(c.CountryId, c.CountryCode, c.Name, c.Continent), s);
                await db.SaveChangesAsync();
                return Results.Created($"{Base}/countries/{c.CountryId}", c);
            }));

        app.MapPut($"{Base}/countries/{{id:int}}", (int id, CountryInput i, OrganizationDb db, ISerializer s) =>
            Escribir(db, ReglasDeOrganizacion.Validar(i), "el código de país", async () =>
            {
                if (await db.Countries.SingleOrDefaultAsync(x => x.CountryId == id) is not { } c) return ContextoConOutbox.NoExiste("el país", id);
                Copiar(i, c);
                db.Anunciar(new CountryUpdated(c.CountryId, c.CountryCode, c.Name, c.Continent), s);
                await db.SaveChangesAsync();
                return Results.Ok(c);
            }));

        app.MapPost($"{Base}/countries/{{id:int}}/retire", (int id, OrganizationDb db, ISerializer s) => CambiarActivo(id, false, db, s));
        app.MapPost($"{Base}/countries/{{id:int}}/reactivate", (int id, OrganizationDb db, ISerializer s) => CambiarActivo(id, true, db, s));

        app.MapPost($"{Base}/branches", (BranchInput i, OrganizationDb db, ISerializer s) =>
            Escribir(db, ReglasDeOrganizacion.Validar(i), "la sucursal", async () =>
            {
                if (await PaisRetirado(i.CountryId, null, db) is { } retirado) return retirado;
                var b = new Branch();
                Copiar(i, b);
                db.Branches.Add(b);
                await db.SaveChangesAsync();
                db.Anunciar(new BranchOpened(b.BranchId, b.Name, b.City, b.CountryId, b.Address, b.IsActive), s);
                await db.SaveChangesAsync();
                return Results.Created($"{Base}/branches/{b.BranchId}", b);
            }));

        app.MapPut($"{Base}/branches/{{id:int}}", (int id, BranchInput i, OrganizationDb db, ISerializer s) =>
            Escribir(db, ReglasDeOrganizacion.Validar(i), "la sucursal", async () =>
            {
                if (await db.Branches.SingleOrDefaultAsync(x => x.BranchId == id) is not { } b) return ContextoConOutbox.NoExiste("la sucursal", id);
                if (await PaisRetirado(i.CountryId, b.CountryId, db) is { } retirado) return retirado;
                Copiar(i, b);
                db.Anunciar(new BranchUpdated(b.BranchId, b.Name, b.City, b.CountryId, b.Address, b.IsActive), s);
                await db.SaveChangesAsync();
                return Results.Ok(b);
            }));

        app.MapPost($"{Base}/employees", (EmployeeInput i, OrganizationDb db, ISerializer s) =>
            Escribir(db, ReglasDeOrganizacion.Validar(i, Hoy()), "el email", async () =>
            {
                var x = new Employee();
                Copiar(i, x);
                db.Employees.Add(x);
                await db.SaveChangesAsync();
                db.Anunciar(new EmployeeHired(x.EmployeeId, x.FirstName, x.LastName, x.Email, x.BranchId, x.HireDate, x.JobTitle, x.IsActive), s);
                await db.SaveChangesAsync();
                return Results.Created($"{Base}/employees/{x.EmployeeId}", x);
            }));

        app.MapPut($"{Base}/employees/{{id:int}}", (int id, EmployeeInput i, OrganizationDb db, ISerializer s) =>
            Escribir(db, ReglasDeOrganizacion.Validar(i, Hoy()), "el email", async () =>
            {
                if (await db.Employees.SingleOrDefaultAsync(e => e.EmployeeId == id) is not { } x) return ContextoConOutbox.NoExiste("el empleado", id);
                Copiar(i, x);
                db.Anunciar(new EmployeeUpdated(x.EmployeeId, x.FirstName, x.LastName, x.Email, x.BranchId, x.HireDate, x.JobTitle, x.IsActive), s);
                await db.SaveChangesAsync();
                return Results.Ok(x);
            }));
    }

    /// <summary>D28: retirar o reactivar un país. Repetirlo no hace nada ni anuncia nada (idempotente).</summary>
    private static Task<IResult> CambiarActivo(int id, bool activo, OrganizationDb db, ISerializer s) =>
        db.EnTransaccion(async () =>
        {
            if (await db.Countries.SingleOrDefaultAsync(x => x.CountryId == id) is not { } c) return ContextoConOutbox.NoExiste("el país", id);
            if (c.IsActive == activo) return Results.Ok(c);
            c.IsActive = activo;
            if (activo) db.Anunciar(new CountryReactivated(id), s); else db.Anunciar(new CountryRetired(id), s);
            await db.SaveChangesAsync();
            return Results.Ok(c);
        }, "el código de país");

    /// <summary>R-maestro-retirado: 400 si la sucursal pasa a usar un país retirado. Si no existe, lo dice la FK (400).</summary>
    private static async Task<IResult?> PaisRetirado(int pais, int? anterior, OrganizationDb db)
    {
        var e = new Dictionary<string, string[]>();
        Forma.NoRetirado(e, "CountryId", "El país", pais, anterior,
            await db.Countries.Where(c => c.CountryId == pais).Select(c => (bool?)c.IsActive).SingleOrDefaultAsync());
        return e.Count > 0 ? Results.ValidationProblem(e) : null;
    }

    private static DateOnly Hoy() => DateOnly.FromDateTime(DateTime.UtcNow);

    private static async Task<IResult> Escribir(OrganizationDb db, Dictionary<string, string[]> errores, string unico, Func<Task<IResult>> trabajo) =>
        errores.Count > 0 ? Results.ValidationProblem(errores) : await db.EnTransaccion(trabajo, unico);

    private static void Copiar(CountryInput i, Country c) => (c.CountryCode, c.Name, c.Continent) = (i.CountryCode, i.Name.Trim(), i.Continent.Trim());
    private static void Copiar(BranchInput i, Branch b) =>
        (b.Name, b.City, b.CountryId, b.Address, b.IsActive) = (i.Name.Trim(), i.City.Trim(), i.CountryId, i.Address.Trim(), i.IsActive);
    private static void Copiar(EmployeeInput i, Employee x) =>
        (x.FirstName, x.LastName, x.Email, x.BranchId, x.HireDate, x.JobTitle, x.IsActive) =
        (i.FirstName.Trim(), i.LastName.Trim(), i.Email.Trim(), i.BranchId, i.HireDate, i.JobTitle.Trim(), i.IsActive);
}
