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
        tickets.MapGet("/", ([AsParameters] FiltroTickets filtro, HttpContext http, ServicioTickets servicio) =>
                servicio.ConsultarAsync(filtro, http.Actor()))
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
        tickets.MapPost("/", async (CrearTicketSolicitud datos, HttpContext http, ServicioTickets servicio) =>
            {
                var creado = await servicio.CrearAsync(datos, http.Actor(), DateTime.UtcNow);
                return TypedResults.Created($"/api/tickets/{creado.Clave}", creado);
            })
            .WithName("CrearTicket")
            .WithSummary("Crea un ticket en el estado inicial del proyecto.");

        tickets.MapPatch("/{clave}", (
                string clave, EditarTicketSolicitud datos, HttpContext http, ServicioTickets servicio) =>
                servicio.EditarAsync(clave, datos, http.Actor(), DateTime.UtcNow))
            .WithName("EditarTicket")
            .WithSummary("Edita título, descripción, tipo, prioridad o etiquetas. Solo cambia lo que llega.");

        tickets.MapPut("/{clave}/responsable", (
                string clave, AsignarSolicitud datos, HttpContext http, ServicioTickets servicio) =>
                servicio.AsignarAsync(clave, datos, http.Actor(), DateTime.UtcNow))
            .WithName("AsignarTicket")
            .WithSummary("Asigna o quita al responsable.");
    }

    private static void MapFlujoDelTicket(RouteGroupBuilder tickets)
    {
        tickets.MapPost("/{clave}/transiciones", (
                string clave, TransicionSolicitud datos, HttpContext http, ServicioTransiciones servicio) =>
                servicio.EjecutarAsync(clave, datos, http.Actor(), DateTime.UtcNow))
            .WithName("EjecutarTransicion")
            .WithSummary("Cambia el estado. Pasar a Hecho pide resolución; reabrir pide motivo.");

        tickets.MapPost("/{clave}/comentarios", (
                string clave, ComentarioSolicitud datos, HttpContext http, ServicioComentarios servicio) =>
                servicio.ComentarAsync(clave, datos, http.Actor(), DateTime.UtcNow))
            .WithName("ComentarTicket")
            .WithSummary("Agrega un comentario.");
    }
}
