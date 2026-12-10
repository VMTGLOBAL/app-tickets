using Viamatica.Tickets.Api.Acceso;
using Viamatica.Tickets.Dominio;
using Viamatica.Tickets.Dominio.Servicios;

namespace Viamatica.Tickets.Api.Endpoints;

public static class ProyectosEndpoints
{
    public static RouteGroupBuilder MapProyectos(this RouteGroupBuilder api)
    {
        var proyectos = api.MapGroup("/proyectos");
        MapProyecto(proyectos);
        MapEstados(proyectos);
        MapTransiciones(proyectos);
        MapTablero(proyectos);
        return api;
    }

    private static void MapProyecto(RouteGroupBuilder proyectos)
    {
        proyectos.MapGet("/", (ServicioProyectos servicio) => servicio.ListarAsync())
            .WithName("ListarProyectos")
            .WithSummary("Lista los proyectos con el conteo de tickets por categoría de estado.");

        proyectos.MapPost("/", async (
                CrearProyectoSolicitud datos, HttpContext http, ServicioProyectos servicio) =>
            {
                var creado = await servicio.CrearAsync(datos, http.Actor());
                return TypedResults.Created($"/api/proyectos/{creado.Clave}", creado);
            })
            .WithName("CrearProyecto")
            .WithSummary("Crea un proyecto con el flujo por defecto.");

        proyectos.MapGet("/{clave}", (string clave, ServicioProyectos servicio) => servicio.ObtenerAsync(clave))
            .WithName("VerProyecto")
            .WithSummary("Devuelve el proyecto.");

        proyectos.MapPost("/{clave}/archivar", (
                string clave, HttpContext http, ServicioProyectos servicio) =>
                servicio.ArchivarAsync(clave, http.Actor()))
            .WithName("ArchivarProyecto")
            .WithSummary("Archiva el proyecto: queda solo para consulta.");

        proyectos.MapGet("/{clave}/flujo", (string clave, ServicioFlujo servicio) => servicio.ObtenerAsync(clave))
            .WithName("VerFlujo")
            .WithSummary("Devuelve los estados y las transiciones del proyecto.");
    }

    private static void MapEstados(RouteGroupBuilder proyectos)
    {
        proyectos.MapPost("/{clave}/estados", (
                string clave, AgregarEstadoSolicitud datos, HttpContext http,
                ServicioFlujo servicio) =>
                servicio.AgregarEstadoAsync(clave, datos, http.Actor()))
            .WithName("AgregarEstado")
            .WithSummary("Agrega un estado al final del flujo.");

        proyectos.MapPut("/{clave}/estados/{estadoId:int}", (
                string clave, int estadoId, ActualizarEstadoSolicitud datos, HttpContext http,
                ServicioFlujo servicio) =>
                servicio.ActualizarEstadoAsync(clave, estadoId, datos, http.Actor()))
            .WithName("ActualizarEstado")
            .WithSummary("Renombra un estado, cambia su categoría o lo reordena.");

        proyectos.MapDelete("/{clave}/estados/{estadoId:int}", (
                string clave, int estadoId, HttpContext http, ServicioFlujo servicio) =>
                servicio.EliminarEstadoAsync(clave, estadoId, http.Actor()))
            .WithName("EliminarEstado")
            .WithSummary("Elimina un estado sin tickets, junto con sus transiciones.");
    }

    private static void MapTransiciones(RouteGroupBuilder proyectos)
    {
        proyectos.MapPost("/{clave}/transiciones", (
                string clave, AgregarTransicionSolicitud datos, HttpContext http,
                ServicioFlujo servicio) =>
                servicio.AgregarTransicionAsync(clave, datos, http.Actor()))
            .WithName("AgregarTransicion")
            .WithSummary("Agrega una transición entre dos estados, por sus nombres.");

        proyectos.MapDelete("/{clave}/transiciones/{transicionId:int}", (
                string clave, int transicionId, HttpContext http, ServicioFlujo servicio) =>
                servicio.EliminarTransicionAsync(clave, transicionId, http.Actor()))
            .WithName("EliminarTransicion")
            .WithSummary("Elimina una transición.");
    }

    private static void MapTablero(RouteGroupBuilder proyectos)
    {
        proyectos.MapGet("/{clave}/tablero", (
                string clave, string? responsable, TipoTicket? tipo, Prioridad? prioridad, string? etiqueta,
                HttpContext http, ServicioTablero servicio) =>
                servicio.ObtenerAsync(clave, new FiltroTickets(
                    Responsable: responsable, Tipo: tipo, Prioridad: prioridad, Etiqueta: etiqueta),
                    http.Actor()))
            .WithName("VerTablero")
            .WithSummary("Columnas del tablero en orden, cada una con sus tickets.");
    }
}
