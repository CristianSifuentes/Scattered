namespace Musa.Services.Sales;

/// <summary>
/// Por qué no se creó un pedido, en «code» del ProblemDetails (D38). El mismo 409 quería decir «sin stock» o «en curso», y
/// solo el texto los distinguía. Es un campo añadido: quien no lo lee sigue igual.
/// </summary>
public static class CodigosDeError
{
    public const string EnCurso = "in_progress", SinStock = "out_of_stock", NoConocido = "unknown_reference", Inactivo = "inactive_reference";
}
