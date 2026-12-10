using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.WebUtilities;
using Viamatica.Tickets.Dominio;

namespace Viamatica.Tickets.Web.Servicios;

/// <summary>La única puerta de la web hacia la API.</summary>
public class ApiCliente(HttpClient http, SesionActual sesion)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    // Acceso y perfil

    public Task<IngresoDto> IngresarAsync(IngresarSolicitud datos) =>
        EnviarAsync<IngresoDto>(HttpMethod.Post, "api/acceso/ingresar", datos);

    public Task SalirAsync() => EnviarSinRespuestaAsync(HttpMethod.Post, "api/acceso/salir");

    public Task<UsuarioDto> VerPerfilAsync() => LeerAsync<UsuarioDto>("api/yo");

    public Task CambiarClaveAsync(CambiarClaveSolicitud datos) =>
        EnviarSinRespuestaAsync(HttpMethod.Put, "api/yo/clave", datos);

    public Task<List<TicketResumen>> MisTicketsAsync() => LeerAsync<List<TicketResumen>>("api/yo/tickets");

    public Task<List<TokenPersonalDto>> ListarTokensAsync() => LeerAsync<List<TokenPersonalDto>>("api/yo/tokens");

    public Task<TokenCreadoDto> CrearTokenAsync(CrearTokenSolicitud datos) =>
        EnviarAsync<TokenCreadoDto>(HttpMethod.Post, "api/yo/tokens", datos);

    public Task RevocarTokenAsync(int id) => EnviarSinRespuestaAsync(HttpMethod.Delete, $"api/yo/tokens/{id}");

    // Usuarios

    public Task<List<UsuarioDto>> ListarUsuariosAsync() => LeerAsync<List<UsuarioDto>>("api/usuarios");

    public Task<List<UsuarioAdministradoDto>> ListarTodosLosUsuariosAsync() =>
        LeerAsync<List<UsuarioAdministradoDto>>("api/usuarios?inactivos=true");

    public Task<UsuarioDto> CrearUsuarioAsync(CrearUsuarioSolicitud datos) =>
        EnviarAsync<UsuarioDto>(HttpMethod.Post, "api/usuarios", datos);

    public Task RestablecerClaveAsync(string alias, RestablecerClaveSolicitud datos) =>
        EnviarSinRespuestaAsync(HttpMethod.Put, $"{Usuario(alias)}/clave", datos);

    public Task CambiarActivoAsync(string alias, CambiarActivoSolicitud datos) =>
        EnviarSinRespuestaAsync(HttpMethod.Put, $"{Usuario(alias)}/activo", datos);

    // Proyectos

    public Task<List<ProyectoResumen>> ListarProyectosAsync() => LeerAsync<List<ProyectoResumen>>("api/proyectos");

    public Task<ProyectoDto> VerProyectoAsync(string clave) => LeerAsync<ProyectoDto>(Proyecto(clave));

    public Task<ProyectoDto> CrearProyectoAsync(CrearProyectoSolicitud datos) =>
        EnviarAsync<ProyectoDto>(HttpMethod.Post, "api/proyectos", datos);

    public Task<TableroDto> VerTableroAsync(string clave, FiltroTickets filtro) =>
        LeerAsync<TableroDto>(ConConsulta($"{Proyecto(clave)}/tablero",
            ("responsable", filtro.Responsable),
            ("tipo", filtro.Tipo?.ToString()),
            ("prioridad", filtro.Prioridad?.ToString()),
            ("etiqueta", filtro.Etiqueta)));

    // Flujo

    public Task<FlujoDto> VerFlujoAsync(string clave) => LeerAsync<FlujoDto>($"{Proyecto(clave)}/flujo");

    public Task<FlujoDto> AgregarEstadoAsync(string clave, AgregarEstadoSolicitud datos) =>
        EnviarAsync<FlujoDto>(HttpMethod.Post, $"{Proyecto(clave)}/estados", datos);

    public Task<FlujoDto> ActualizarEstadoAsync(string clave, int estadoId, ActualizarEstadoSolicitud datos) =>
        EnviarAsync<FlujoDto>(HttpMethod.Put, $"{Proyecto(clave)}/estados/{estadoId}", datos);

    public Task<FlujoDto> EliminarEstadoAsync(string clave, int estadoId) =>
        EnviarAsync<FlujoDto>(HttpMethod.Delete, $"{Proyecto(clave)}/estados/{estadoId}");

    public Task<FlujoDto> AgregarTransicionAsync(string clave, AgregarTransicionSolicitud datos) =>
        EnviarAsync<FlujoDto>(HttpMethod.Post, $"{Proyecto(clave)}/transiciones", datos);

    public Task<FlujoDto> EliminarTransicionAsync(string clave, int transicionId) =>
        EnviarAsync<FlujoDto>(HttpMethod.Delete, $"{Proyecto(clave)}/transiciones/{transicionId}");

    // Tickets

    public Task<PaginaTickets> ConsultarTicketsAsync(FiltroTickets filtro) =>
        LeerAsync<PaginaTickets>(ConConsulta("api/tickets",
            ("proyecto", filtro.Proyecto),
            ("estado", filtro.Estado),
            ("categoria", filtro.Categoria?.ToString()),
            ("tipo", filtro.Tipo?.ToString()),
            ("prioridad", filtro.Prioridad?.ToString()),
            ("responsable", filtro.Responsable),
            ("etiqueta", filtro.Etiqueta),
            ("texto", filtro.Texto),
            ("pagina", filtro.Pagina?.ToString()),
            ("tamano", filtro.Tamano?.ToString())));

    public Task<TicketDetalle> VerTicketAsync(string clave) => LeerAsync<TicketDetalle>(Ticket(clave));

    public Task<List<TransicionDisponible>> ListarTransicionesAsync(string clave) =>
        LeerAsync<List<TransicionDisponible>>($"{Ticket(clave)}/transiciones");

    public Task<TicketDetalle> CrearTicketAsync(CrearTicketSolicitud datos) =>
        EnviarAsync<TicketDetalle>(HttpMethod.Post, "api/tickets", datos);

    public Task<TicketDetalle> EditarTicketAsync(string clave, EditarTicketSolicitud datos) =>
        EnviarAsync<TicketDetalle>(HttpMethod.Patch, Ticket(clave), datos);

    public Task<TicketDetalle> AsignarAsync(string clave, AsignarSolicitud datos) =>
        EnviarAsync<TicketDetalle>(HttpMethod.Put, $"{Ticket(clave)}/responsable", datos);

    public Task<TicketDetalle> EjecutarTransicionAsync(string clave, TransicionSolicitud datos) =>
        EnviarAsync<TicketDetalle>(HttpMethod.Post, $"{Ticket(clave)}/transiciones", datos);

    public Task<TicketDetalle> ComentarAsync(string clave, ComentarioSolicitud datos) =>
        EnviarAsync<TicketDetalle>(HttpMethod.Post, $"{Ticket(clave)}/comentarios", datos);

    private static string Usuario(string alias) => $"api/usuarios/{Uri.EscapeDataString(alias)}";

    private static string Proyecto(string clave) => $"api/proyectos/{Uri.EscapeDataString(clave)}";

    private static string Ticket(string clave) => $"api/tickets/{Uri.EscapeDataString(clave)}";

    private static string ConConsulta(string ruta, params (string Nombre, string? Valor)[] parametros) =>
        QueryHelpers.AddQueryString(ruta, parametros
            .Where(p => !string.IsNullOrWhiteSpace(p.Valor))
            .Select(p => KeyValuePair.Create(p.Nombre, p.Valor)));

    private Task<T> LeerAsync<T>(string ruta) => EnviarAsync<T>(HttpMethod.Get, ruta);

    private Task<T> EnviarAsync<T>(HttpMethod metodo, string ruta, object? cuerpo = null) =>
        PedirAsync(metodo, ruta, cuerpo, async r => (await r.Content.ReadFromJsonAsync<T>(Json))!);

    /// <summary>Para las rutas que responden 204.</summary>
    private Task EnviarSinRespuestaAsync(HttpMethod metodo, string ruta, object? cuerpo = null) =>
        PedirAsync(metodo, ruta, cuerpo, _ => Task.FromResult(true));

    private async Task<T> PedirAsync<T>(
        HttpMethod metodo, string ruta, object? cuerpo, Func<HttpResponseMessage, Task<T>> leer)
    {
        using var solicitud = Armar(metodo, ruta, cuerpo);
        try
        {
            using var respuesta = await http.SendAsync(solicitud);
            if (respuesta.IsSuccessStatusCode) return await leer(respuesta);
            throw new ErrorApi(await LeerMensajeAsync(respuesta), codigo: respuesta.StatusCode);
        }
        catch (Exception causa) when (causa is HttpRequestException or TaskCanceledException)
        {
            throw new ErrorApi("No se pudo conectar con la API. Comprueba que esté en marcha.", causa);
        }
        catch (JsonException causa)
        {
            throw new ErrorApi("La API respondió algo que la web no entiende.", causa);
        }
    }

    private HttpRequestMessage Armar(HttpMethod metodo, string ruta, object? cuerpo)
    {
        var solicitud = new HttpRequestMessage(metodo, ruta);
        if (cuerpo is not null) solicitud.Content = JsonContent.Create(cuerpo, cuerpo.GetType(), options: Json);
        if (sesion.Token is { } token) solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return solicitud;
    }

    private static async Task<string> LeerMensajeAsync(HttpResponseMessage respuesta)
    {
        var generico = $"La API respondió con el código {(int)respuesta.StatusCode}.";
        try
        {
            var error = await respuesta.Content.ReadFromJsonAsync<RespuestaError>(Json);
            return string.IsNullOrWhiteSpace(error?.Mensaje) ? generico : error.Mensaje;
        }
        catch (JsonException)
        {
            return generico;
        }
    }
}
