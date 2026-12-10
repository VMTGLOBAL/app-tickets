using Viamatica.Tickets.Api.Acceso;
using Viamatica.Tickets.Dominio;
using Viamatica.Tickets.Dominio.Servicios;

namespace Viamatica.Tickets.Api.Endpoints;

public static class UsuariosEndpoints
{
    public static RouteGroupBuilder MapUsuarios(this RouteGroupBuilder api)
    {
        var usuarios = api.MapGroup("/usuarios");
        MapLista(usuarios);
        MapAdministracion(usuarios);
        return api;
    }

    private static void MapLista(RouteGroupBuilder usuarios)
    {
        usuarios.MapGet("/", async (bool? inactivos, HttpContext http, ServicioUsuarios servicio) =>
                inactivos == true
                    ? Results.Ok(await servicio.ListarTodosAsync(http.Actor()))
                    : Results.Ok(await servicio.ListarAsync()))
            .Produces<IReadOnlyList<UsuarioDto>>()
            .WithName("ListarUsuarios")
            .WithSummary("Usuarios activos; con inactivos=true, todos (solo administradores).");
    }

    private static void MapAdministracion(RouteGroupBuilder usuarios)
    {
        usuarios.MapPost("/", async (CrearUsuarioSolicitud datos, HttpContext http, ServicioUsuarios servicio) =>
            {
                var creado = await servicio.CrearAsync(datos, http.Actor());
                return TypedResults.Created($"/api/usuarios/{creado.Alias}", creado);
            })
            .WithName("CrearUsuario")
            .WithSummary("Crea un usuario con su clave inicial. Solo administradores.");

        usuarios.MapPut("/{alias}/clave", async (
                string alias, RestablecerClaveSolicitud datos, HttpContext http, ServicioUsuarios servicio) =>
            {
                await servicio.RestablecerClaveAsync(alias, datos, http.Actor());
                return TypedResults.NoContent();
            })
            .WithName("RestablecerClave")
            .WithSummary("Pone una clave nueva y cierra las sesiones de ese usuario. Solo administradores.");

        usuarios.MapPut("/{alias}/activo", async (
                string alias, CambiarActivoSolicitud datos, HttpContext http, ServicioUsuarios servicio) =>
            {
                await servicio.CambiarActivoAsync(alias, datos, http.Actor());
                return TypedResults.NoContent();
            })
            .WithName("CambiarActivo")
            .WithSummary("Activa o desactiva; desactivar revoca sus tokens. Solo administradores.");
    }
}
