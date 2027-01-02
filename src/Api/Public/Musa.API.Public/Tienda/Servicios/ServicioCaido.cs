using System.Text.Json;

namespace Musa.API.Public.Tienda;

/// <summary>Un servicio de Musa no respondió, o respondió algo que no se puede usar.</summary>
public sealed class ServicioCaido(string servicio, Exception? causa = null) : Exception($"{servicio} no respondió", causa);
