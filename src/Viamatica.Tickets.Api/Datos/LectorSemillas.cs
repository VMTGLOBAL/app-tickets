using System.Text.Json;
using System.Text.Json.Serialization;
using Viamatica.Tickets.Dominio.Errores;

namespace Viamatica.Tickets.Api.Datos;

/// <summary>Lee los archivos de semillas y dice dónde está lo que no sirve.</summary>
internal static class LectorSemillas
{
    private static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    public static List<T> Leer<T>(string carpeta, string archivo)
    {
        var ruta = Path.Combine(carpeta, archivo);
        if (!File.Exists(ruta)) throw new InvalidOperationException($"No se encontró la semilla {ruta}.");

        try
        {
            return JsonSerializer.Deserialize<List<T>>(File.ReadAllText(ruta), Opciones) ?? [];
        }
        catch (JsonException error)
        {
            // Solo la posición: el mensaje del lector podría citar parte de una clave.
            throw new InvalidOperationException(
                $"Semilla no válida en {ruta}, línea {error.LineNumber + 1}: revisa el formato JSON.");
        }
    }

    /// <summary>En data/privado/ cada archivo es opcional.</summary>
    public static List<T> LeerSiExiste<T>(string carpeta, string archivo) =>
        File.Exists(Path.Combine(carpeta, archivo)) ? Leer<T>(carpeta, archivo) : [];

    public static TValor Buscar<TValor>(IReadOnlyDictionary<string, TValor> valores, string alias) =>
        valores.GetValueOrDefault(alias) ?? throw new NoEncontrado($"No existe el usuario «{alias}».");

    public static void Intentar(string donde, Action accion)
    {
        try
        {
            accion();
        }
        catch (Exception error) when (error is ErrorDominio or NoEncontrado)
        {
            throw new InvalidOperationException($"Semilla no válida en {donde}: {error.Message}", error);
        }
    }
}
