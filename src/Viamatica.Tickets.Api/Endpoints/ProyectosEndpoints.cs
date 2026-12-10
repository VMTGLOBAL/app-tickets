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
                CrearProyectoSolicitud datos, HttpRequest http, ResolvedorActor actor, ServicioProyectos servicio) =>
            {
                await actor.ResolverAsync(http);
                var creado = await servicio.CrearAsync(datos);
                return TypedResults.Created($"/api/proyectos/{creado.Clave}", creado);
            })
            .WithName("CrearProyecto")
            .WithSummary("Crea un proyecto con el flujo por defecto.");

        proyectos.MapGet("/{clave}", (string clave, ServicioProyectos servicio) => servicio.ObtenerAsync(clave))
            .WithName("VerProyecto")
            .WithSummary("Devuelve el proyecto.");

        proyectos.MapPost("/{clave}/archivar", async (
                string clave, HttpRequest http, ResolvedorActor actor, ServicioProyectos servicio) =>
            {
                await actor.ResolverAsync(http);
                return await servicio.ArchivarAsync(clave);
            })
            .WithName("ArchivarProyecto")
            .WithSummary("Archiva el proyecto: queda solo para consulta.");

        proyectos.MapGet("/{clave}/flujo", (string clave, ServicioFlujo servicio) => servicio.ObtenerAsync(clave))
            .WithName("VerFlujo")
            .WithSummary("Devuelve los estados y las transiciones del proyecto.");
    }

    private static void MapEstados(RouteGroupBuilder proyectos)
    {
        proyectos.MapPost("/{clave}/estados", async (
                string clave, AgregarEstadoSolicitud datos, HttpRequest http,
                ResolvedorActor actor, ServicioFlujo servicio) =>
            {
                await actor.ResolverAsync(http);
                return await servicio.AgregarEstadoAsync(clave, datos);
            })
            .WithName("AgregarEstado")
            .WithSummary("Agrega un estado al final del flujo.");

        proyectos.MapPut("/{clave}/estados/{estadoId:int}", async (
                string clave, int estadoId, ActualizarEstadoSolicitud datos, HttpRequest http,
                ResolvedorActor actor, ServicioFlujo servicio) =>
            {
                await actor.ResolverAsync(http);
                return await servicio.ActualizarEstadoAsync(clave, estadoId, datos);
            })
            .WithName("ActualizarEstado")
            .WithSummary("Renombra un estado, cambia su categoría o lo reordena.");

        proyectos.MapDelete("/{clave}/estados/{estadoId:int}", async (
                string clave, int estadoId, HttpRequest http, ResolvedorActor actor, ServicioFlujo servicio) =>
            {
                await actor.ResolverAsync(http);
                return await servicio.EliminarEstadoAsync(clave, estadoId);
            })
            .WithName("EliminarEstado")
            .WithSummary("Elimina un estado sin tickets, junto con sus transiciones.");
    }

    private static void MapTransiciones(RouteGroupBuilder proyectos)
    {
        proyectos.MapPost("/{clave}/transiciones", async (
                string clave, AgregarTransicionSolicitud datos, HttpRequest http,
                ResolvedorActor actor, ServicioFlujo servicio) =>
            {
                await actor.ResolverAsync(http);
                return await servicio.AgregarTransicionAsync(clave, datos);
            })
            .WithName("AgregarTransicion")
            .WithSummary("Agrega una transición entre dos estados, por sus nombres.");

        proyectos.MapDelete("/{clave}/transiciones/{transicionId:int}", async (
                string clave, int transicionId, HttpRequest http, ResolvedorActor actor, ServicioFlujo servicio) =>
            {
                await actor.ResolverAsync(http);
                return await servicio.EliminarTransicionAsync(clave, transicionId);
            })
            .WithName("EliminarTransicion")
            .WithSummary("Elimina una transición.");
    }

    private static void MapTablero(RouteGroupBuilder proyectos)
    {
        proyectos.MapGet("/{clave}/tablero", (
                string clave, string? responsable, TipoTicket? tipo, Prioridad? prioridad, string? etiqueta,
                ServicioTablero servicio) =>
                servicio.ObtenerAsync(clave, new FiltroTickets(
                    Responsable: responsable, Tipo: tipo, Prioridad: prioridad, Etiqueta: etiqueta)))
            .WithName("VerTablero")
            .WithSummary("Columnas del tablero en orden, cada una con sus tickets.");
    }
}
