using Viamatica.Tickets.Dominio.Servicios;

namespace Viamatica.Tickets.Api.Endpoints;

public static class UsuariosEndpoints
{
    public static RouteGroupBuilder MapUsuarios(this RouteGroupBuilder api)
    {
        api.MapGet("/usuarios", (ServicioUsuarios servicio) => servicio.ListarAsync())
            .WithName("ListarUsuarios")
            .WithSummary("Lista los usuarios activos.");
        return api;
    }
}
