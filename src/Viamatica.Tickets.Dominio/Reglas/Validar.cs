namespace Viamatica.Tickets.Dominio.Reglas;

public static class Validar
{
    /// <summary>Quita los espacios de los extremos y exige la longitud indicada.</summary>
    public static string Longitud(string? valor, int minimo, int maximo, string mensaje)
    {
        var limpio = (valor ?? "").Trim();
        if (limpio.Length < minimo || limpio.Length > maximo) throw new ErrorDominio(mensaje);
        return limpio;
    }
}
