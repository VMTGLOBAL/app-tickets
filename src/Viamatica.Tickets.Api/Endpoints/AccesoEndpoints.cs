using Viamatica.Tickets.Api.Acceso;
using Viamatica.Tickets.Dominio;
using Viamatica.Tickets.Dominio.Servicios;

namespace Viamatica.Tickets.Api.Endpoints;

public static class AccesoEndpoints
{
    public static RouteGroupBuilder MapAcceso(this RouteGroupBuilder api)
    {
        MapSesion(api);
        var yo = api.MapGroup("/yo");
        MapPerfil(yo);
        MapTokens(yo);
        return api;
    }

    private static void MapSesion(RouteGroupBuilder api)
    {
        api.MapPost("/acceso/ingresar", (IngresarSolicitud datos, ServicioAcceso servicio) =>
                servicio.IngresarAsync(datos.Alias, datos.Clave, DateTime.UtcNow))
            .WithMetadata(new PermitirSinToken())
            .WithName("Ingresar")
            .WithSummary("Cambia alias y clave por un token de sesión. Es la única ruta sin token.");

        api.MapPost("/acceso/salir", async (HttpContext http, ServicioAcceso servicio) =>
            {
                await servicio.SalirAsync(http.Actor());
                return TypedResults.NoContent();
            })
            .WithName("Salir")
            .WithSummary("Revoca el token de sesión con el que se llama.");
    }

    private static void MapPerfil(RouteGroupBuilder yo)
    {
        yo.MapGet("/", (HttpContext http, ServicioUsuarios servicio) => servicio.PerfilAsync(http.Actor()))
            .WithName("VerPerfil")
            .WithSummary("El usuario dueño del token.");

        yo.MapPut("/clave", async (CambiarClaveSolicitud datos, HttpContext http, ServicioAcceso servicio) =>
            {
                await servicio.CambiarClaveAsync(datos, http.Actor());
                return TypedResults.NoContent();
            })
            .WithName("CambiarClave")
            .WithSummary("Cambia la propia clave y cierra las demás sesiones.");

        yo.MapGet("/tickets", (HttpContext http, ServicioTickets servicio) => servicio.MisTicketsAsync(http.Actor()))
            .WithName("MisTickets")
            .WithSummary("Tus tickets sin resolver, los urgentes y antiguos primero.");
    }

    private static void MapTokens(RouteGroupBuilder yo)
    {
        yo.MapGet("/tokens", (HttpContext http, ServicioTokens servicio) => servicio.ListarAsync(http.Actor()))
            .WithName("ListarTokens")
            .WithSummary("Tus tokens personales vigentes, sin el token.");

        yo.MapPost("/tokens", async (CrearTokenSolicitud datos, HttpContext http, ServicioTokens servicio) =>
            {
                var creado = await servicio.CrearAsync(datos, http.Actor(), DateTime.UtcNow);
                return TypedResults.Created($"/api/yo/tokens/{creado.Id}", creado);
            })
            .WithName("CrearToken")
            .WithSummary("Crea un token personal. El token en claro solo sale en esta respuesta.");

        yo.MapDelete("/tokens/{id:int}", async (int id, HttpContext http, ServicioTokens servicio) =>
            {
                await servicio.RevocarAsync(id, http.Actor());
                return TypedResults.NoContent();
            })
            .WithName("RevocarToken")
            .WithSummary("Revoca un token personal propio.");
    }
}
