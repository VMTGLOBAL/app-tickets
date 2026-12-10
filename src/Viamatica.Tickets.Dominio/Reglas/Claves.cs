namespace Viamatica.Tickets.Dominio.Reglas;

public static class Claves
{
    /// <summary>Las claves se buscan en mayúsculas, para que los tres motores respondan igual.</summary>
    public static string Normalizar(string? clave) => (clave ?? "").Trim().ToUpperInvariant();
}
