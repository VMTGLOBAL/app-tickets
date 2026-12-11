using System.Globalization;
using Viamatica.Tickets.Dominio.Reglas;

namespace Viamatica.Tickets.Web.Servicios;

public static class Formato
{
    /// <summary>
    /// Tope de los campos de texto en el navegador. Queda por encima de los límites del Dominio, para que
    /// sea la API la que diga cuál es el límite, y dentro de lo que admite la conexión con el servidor.
    /// </summary>
    public const int MaximoCampo = 20_000;

    public static string Fecha(DateTime fecha) =>
        fecha.ToLocalTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    public static string FechaHora(DateTime fecha) =>
        fecha.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    public static string Texto(Enum valor) => Rotulos.De(valor);

    /// <summary>«Lucía Paredes» da «LP», para el círculo del responsable.</summary>
    public static string Iniciales(string nombre) => string.Concat(
        nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpper(p[0], CultureInfo.InvariantCulture)));

    /// <summary>Convierte «a, b ,c» en la lista que espera la API.</summary>
    public static List<string> Etiquetas(string texto) =>
        [.. texto.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
}
