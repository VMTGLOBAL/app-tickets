using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Viamatica.Tickets.Dominio;

namespace Viamatica.Tickets.Mcp;

/// <summary>Único punto del servidor que habla con la API (ver docs/api.md).</summary>
public sealed class ClienteTickets(HttpClient http)
{
    private const string AyudaToken =
        "Crea un token en Perfil → Tokens personales y guárdalo en la variable de entorno TICKETS_TOKEN. "
        + "Después reinicia Claude Code.";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public Task<IReadOnlyList<TicketResumen>> MisTicketsAsync(CancellationToken cancelacion) =>
        LeerAsync<IReadOnlyList<TicketResumen>>("yo/tickets", cancelacion);

    public Task<TicketDetalle> VerTicketAsync(string clave, CancellationToken cancelacion) =>
        LeerAsync<TicketDetalle>($"tickets/{Segmento(clave)}", cancelacion);

    /// <summary>Evita que una clave vacía o con puntos termine llamando a otra ruta.</summary>
    private static string Segmento(string clave) => clave.Trim() switch
    {
        "" or "." or ".." => throw new ErrorTickets("Indica la clave del ticket, por ejemplo VIA-12."),
        var limpia => Uri.EscapeDataString(limpia)
    };

    private async Task<T> LeerAsync<T>(string ruta, CancellationToken cancelacion)
    {
        if (http.DefaultRequestHeaders.Authorization is null)
        {
            throw new ErrorTickets($"Falta el token. {AyudaToken}");
        }

        try
        {
            using var respuesta = await http.GetAsync(ruta, cancelacion);
            if (!respuesta.IsSuccessStatusCode)
            {
                throw await ErrorDeAsync(respuesta, cancelacion);
            }

            return await respuesta.Content.ReadFromJsonAsync<T>(Json, cancelacion)
                ?? throw new ErrorTickets("La API devolvió una respuesta vacía.");
        }
        catch (HttpRequestException)
        {
            throw new ErrorTickets(SinConexion());
        }
        catch (TaskCanceledException) when (!cancelacion.IsCancellationRequested)
        {
            throw new ErrorTickets(SinConexion());
        }
        catch (JsonException)
        {
            throw new ErrorTickets("La respuesta de la API no se pudo leer. Revisa TICKETS_API_URL.");
        }
    }

    private static async Task<ErrorTickets> ErrorDeAsync(
        HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        var mensaje = await MensajeDeAsync(respuesta, cancelacion)
            ?? $"La API respondió {(int)respuesta.StatusCode} sin un mensaje.";

        return new ErrorTickets(respuesta.StatusCode == HttpStatusCode.Unauthorized
            ? $"{mensaje}\n{AyudaToken}"
            : mensaje);
    }

    private static async Task<string?> MensajeDeAsync(
        HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        try
        {
            var error = await respuesta.Content.ReadFromJsonAsync<RespuestaError>(Json, cancelacion);
            return error?.Mensaje;
        }
        catch (Exception excepcion) when (excepcion is JsonException or NotSupportedException)
        {
            return null;
        }
    }

    private string SinConexion() =>
        $"No se pudo conectar con la API en {http.BaseAddress}. "
        + "Comprueba que esté levantada o revisa TICKETS_API_URL.";
}
