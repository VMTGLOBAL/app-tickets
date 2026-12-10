using Viamatica.Tickets.Api.Acceso;
using Viamatica.Tickets.Dominio;
using Viamatica.Tickets.Dominio.Servicios;

namespace Viamatica.Tickets.Api.Endpoints;

public static class TicketsEndpoints
{
    public static RouteGroupBuilder MapTickets(this RouteGroupBuilder api)
    {
        var tickets = api.MapGroup("/tickets");
        MapLecturas(tickets);
        MapEdicion(tickets);
        MapFlujoDelTicket(tickets);
        return api;
    }

    private static void MapLecturas(RouteGroupBuilder tickets)
    {
        tickets.MapGet("/", ([AsParameters] FiltroTickets filtro, ServicioTickets servicio) =>
                servicio.ConsultarAsync(filtro))
            .WithName("ListarTickets")
            .WithSummary("Consulta paginada de tickets, los actualizados más recientes primero.");

        tickets.MapGet("/{clave}", (string clave, ServicioTickets servicio) => servicio.ObtenerAsync(clave))
            .WithName("VerTicket")
            .WithSummary("Detalle del ticket con comentarios, historial y transiciones disponibles.");

        tickets.MapGet("/{clave}/historial", (string clave, ServicioTickets servicio) => servicio.HistorialAsync(clave))
            .WithName("VerHistorial")
            .WithSummary("Historial del ticket, del cambio más reciente al más antiguo.");

        tickets.MapGet("/{clave}/transiciones", (string clave, ServicioTransiciones servicio) =>
                servicio.ListarDisponiblesAsync(clave))
            .WithName("ListarTransiciones")
            .WithSummary("Transiciones disponibles desde el estado actual y qué pide cada una.");
    }

    private static void MapEdicion(RouteGroupBuilder tickets)
    {
        tickets.MapPost("/", async (
                CrearTicketSolicitud datos, HttpRequest http, ResolvedorActor actor, ServicioTickets servicio) =>
            {
                var actorId = await actor.ResolverAsync(http);
                var creado = await servicio.CrearAsync(datos, actorId, DateTime.UtcNow);
                return TypedResults.Created($"/api/tickets/{creado.Clave}", creado);
            })
            .WithName("CrearTicket")
            .WithSummary("Crea un ticket en el estado inicial del proyecto.");

        tickets.MapPatch("/{clave}", async (
                string clave, EditarTicketSolicitud datos, HttpRequest http,
                ResolvedorActor actor, ServicioTickets servicio) =>
            {
                var actorId = await actor.ResolverAsync(http);
                return await servicio.EditarAsync(clave, datos, actorId, DateTime.UtcNow);
            })
            .WithName("EditarTicket")
            .WithSummary("Edita título, descripción, tipo, prioridad o etiquetas. Solo cambia lo que llega.");

        tickets.MapPut("/{clave}/responsable", async (
                string clave, AsignarSolicitud datos, HttpRequest http,
                ResolvedorActor actor, ServicioTickets servicio) =>
            {
                var actorId = await actor.ResolverAsync(http);
                return await servicio.AsignarAsync(clave, datos, actorId, DateTime.UtcNow);
            })
            .WithName("AsignarTicket")
            .WithSummary("Asigna o quita al responsable.");
    }

    private static void MapFlujoDelTicket(RouteGroupBuilder tickets)
    {
        tickets.MapPost("/{clave}/transiciones", async (
                string clave, TransicionSolicitud datos, HttpRequest http,
                ResolvedorActor actor, ServicioTransiciones servicio) =>
            {
                var actorId = await actor.ResolverAsync(http);
                return await servicio.EjecutarAsync(clave, datos, actorId, DateTime.UtcNow);
            })
            .WithName("EjecutarTransicion")
            .WithSummary("Cambia el estado. Pasar a Hecho pide resolución; reabrir pide motivo.");

        tickets.MapPost("/{clave}/comentarios", async (
                string clave, ComentarioSolicitud datos, HttpRequest http,
                ResolvedorActor actor, ServicioComentarios servicio) =>
            {
                var actorId = await actor.ResolverAsync(http);
                return await servicio.ComentarAsync(clave, datos, actorId, DateTime.UtcNow);
            })
            .WithName("ComentarTicket")
            .WithSummary("Agrega un comentario.");
    }
}
