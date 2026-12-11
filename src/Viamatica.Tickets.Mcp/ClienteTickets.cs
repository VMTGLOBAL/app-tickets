using System.Globalization;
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

    public Task<IReadOnlyList<ProyectoResumen>> ProyectosAsync(CancellationToken cancelacion) =>
        LeerAsync<IReadOnlyList<ProyectoResumen>>("proyectos", cancelacion);

    public Task<FlujoDto> FlujoAsync(string proyecto, CancellationToken cancelacion)
    {
        var clave = Segmento(proyecto, "Indica la clave del proyecto, por ejemplo VIA.");
        return LeerAsync<FlujoDto>($"proyectos/{clave}/flujo", cancelacion);
    }

    public Task<PaginaTickets> BuscarTicketsAsync(FiltroTickets filtro, CancellationToken cancelacion) =>
        LeerAsync<PaginaTickets>($"tickets{Consulta(filtro)}", cancelacion);

    public Task<TicketDetalle> VerTicketAsync(string clave, CancellationToken cancelacion) =>
        LeerAsync<TicketDetalle>(RutaTicket(clave), cancelacion);

    public Task<TicketDetalle> CrearTicketAsync(
        CrearTicketSolicitud solicitud, CancellationToken cancelacion) =>
        EscribirAsync(HttpMethod.Post, "tickets", solicitud, cancelacion);

    public Task<TicketDetalle> ComentarAsync(
        string clave, ComentarioSolicitud solicitud, CancellationToken cancelacion) =>
        EscribirAsync(HttpMethod.Post, $"{RutaTicket(clave)}/comentarios", solicitud, cancelacion);

    public Task<TicketDetalle> AsignarAsync(
        string clave, AsignarSolicitud solicitud, CancellationToken cancelacion) =>
        EscribirAsync(HttpMethod.Put, $"{RutaTicket(clave)}/responsable", solicitud, cancelacion);

    public Task<TicketDetalle> CambiarEstadoAsync(
        string clave, TransicionSolicitud solicitud, CancellationToken cancelacion) =>
        EscribirAsync(HttpMethod.Post, $"{RutaTicket(clave)}/transiciones", solicitud, cancelacion);

    private static string RutaTicket(string clave) =>
        $"tickets/{Segmento(clave, "Indica la clave del ticket, por ejemplo VIA-12.")}";

    /// <summary>Evita que una clave vacía o con puntos termine llamando a otra ruta.</summary>
    private static string Segmento(string clave, string aviso) => clave.Trim() switch
    {
        "" or "." or ".." => throw new ErrorTickets(aviso),
        var limpia => Uri.EscapeDataString(limpia)
    };

    private static string Consulta(FiltroTickets filtro)
    {
        (string Nombre, string? Valor)[] campos =
        [
            ("proyecto", filtro.Proyecto),
            ("texto", filtro.Texto),
            ("estado", filtro.Estado),
            ("prioridad", filtro.Prioridad?.ToString()),
            ("responsable", filtro.Responsable),
            ("tamano", filtro.Tamano?.ToString(CultureInfo.InvariantCulture))
        ];

        var partes = campos
            .Where(c => !string.IsNullOrWhiteSpace(c.Valor))
            .Select(c => $"{c.Nombre}={Uri.EscapeDataString(c.Valor!.Trim())}")
            .ToList();

        return partes.Count == 0 ? "" : $"?{string.Join('&', partes)}";
    }

    private Task<T> LeerAsync<T>(string ruta, CancellationToken cancelacion) =>
        EnviarAsync<T>(new HttpRequestMessage(HttpMethod.Get, ruta), "", cancelacion);

    private Task<TicketDetalle> EscribirAsync<TCuerpo>(
        HttpMethod metodo, string ruta, TCuerpo cuerpo, CancellationToken cancelacion)
    {
        var solicitud = new HttpRequestMessage(metodo, ruta)
        {
            Content = JsonContent.Create(cuerpo, options: Json)
        };

        // Sin respuesta no se sabe si la API alcanzó a guardar: repetir a ciegas podría duplicar.
        const string aviso = " El cambio pudo haberse guardado: compruébalo antes de repetirlo.";
        return EnviarAsync<TicketDetalle>(solicitud, aviso, cancelacion);
    }

    /// <param name="aviso">Se agrega a los fallos tras los que no se sabe si la API guardó el cambio.</param>
    private async Task<T> EnviarAsync<T>(
        HttpRequestMessage solicitud, string aviso, CancellationToken cancelacion)
    {
        using var _ = solicitud;
        ComprobarConfiguracion();

        try
        {
            using var respuesta = await http.SendAsync(solicitud, cancelacion);
            if (!respuesta.IsSuccessStatusCode)
            {
                throw await ErrorDeAsync(respuesta, cancelacion);
            }

            return await respuesta.Content.ReadFromJsonAsync<T>(Json, cancelacion)
                ?? throw new ErrorTickets($"La API devolvió una respuesta vacía.{aviso}");
        }
        catch (HttpRequestException)
        {
            throw new ErrorTickets(SinConexion() + aviso);
        }
        catch (TaskCanceledException) when (!cancelacion.IsCancellationRequested)
        {
            throw new ErrorTickets(SinConexion() + aviso);
        }
        catch (JsonException)
        {
            throw new ErrorTickets($"La respuesta de la API no se pudo leer. Revisa TICKETS_API_URL.{aviso}");
        }
    }

    private void ComprobarConfiguracion()
    {
        if (http.BaseAddress is null)
        {
            throw new ErrorTickets(
                "TICKETS_API_URL no es una dirección válida; usa, por ejemplo, http://localhost:5180.");
        }

        if (http.DefaultRequestHeaders.Authorization is null)
        {
            throw new ErrorTickets($"Falta el token. {AyudaToken}");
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
