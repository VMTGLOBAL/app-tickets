using System.ComponentModel;
using ModelContextProtocol.Server;
using Viamatica.Tickets.Dominio;

namespace Viamatica.Tickets.Mcp.Herramientas;

/// <summary>Herramientas que escriben. Todo queda a nombre de la persona dueña del token.</summary>
[McpServerToolType]
public sealed class HerramientasCambio(ClienteTickets cliente)
{
    [McpServerTool(Name = "crear_ticket", Title = "Crear ticket", Destructive = false)]
    [Description("Crea un ticket nuevo en un proyecto. Úsala solo cuando la persona pida registrar trabajo "
        + "o un error; antes conviene buscar que no exista ya.")]
    public async Task<string> CrearTicketAsync(
        [Description("Clave del proyecto, por ejemplo VIA.")] string proyecto,
        [Description("Tipo de ticket.")] TipoTicket tipo,
        [Description("Título corto y concreto, de 5 a 150 caracteres.")] string titulo,
        [Description("Descripción en Markdown.")] string descripcion,
        [Description("Prioridad; si se omite queda Media.")] Prioridad? prioridad = null,
        [Description("true para que quede asignado a quien usa el servidor.")] bool asignarmelo = false,
        CancellationToken cancelacion = default)
    {
        var solicitud = new CrearTicketSolicitud(
            proyecto,
            tipo,
            titulo,
            descripcion,
            prioridad,
            Responsable: asignarmelo ? "yo" : null);

        return Formato.Cambio("Ticket creado.", await cliente.CrearTicketAsync(solicitud, cancelacion));
    }

    [McpServerTool(Name = "comentar_ticket", Title = "Comentar ticket", Destructive = false)]
    [Description("Agrega un comentario a un ticket. Úsala para dejar avances, hallazgos o preguntas "
        + "sin cambiar su estado.")]
    public async Task<string> ComentarTicketAsync(
        [Description("Clave del ticket, por ejemplo VIA-12.")] string clave,
        [Description("Texto del comentario, de 1 a 4000 caracteres.")] string texto,
        CancellationToken cancelacion = default)
    {
        var ticket = await cliente.ComentarAsync(clave, new ComentarioSolicitud(texto), cancelacion);
        return Formato.Cambio("Comentario agregado.", ticket);
    }

    [McpServerTool(Name = "tomar_ticket", Title = "Tomar ticket", Idempotent = true)]
    [Description("Asigna un ticket a la persona que usa el servidor, reemplazando a quien lo tenga. "
        + "Úsala cuando vaya a empezar a trabajar en él. No cambia el estado.")]
    public async Task<string> TomarTicketAsync(
        [Description("Clave del ticket, por ejemplo VIA-12.")] string clave,
        CancellationToken cancelacion = default)
    {
        var ticket = await cliente.AsignarAsync(clave, new AsignarSolicitud("yo"), cancelacion);
        return Formato.Cambio("Ahora eres responsable del ticket.", ticket);
    }

    [McpServerTool(Name = "cambiar_estado", Title = "Cambiar estado")]
    [Description("Mueve un ticket a otro estado por una de sus transiciones disponibles. Antes usa ver_ticket "
        + "para saber a qué estados puede ir y qué exige cada uno. Terminarlo pide una nota de resolución; "
        + "reabrirlo, un motivo.")]
    public async Task<string> CambiarEstadoAsync(
        [Description("Clave del ticket, por ejemplo VIA-12.")] string clave,
        [Description("Nombre del estado al que pasa, tal como aparece en las transiciones disponibles.")]
        string estadoDestino,
        [Description("Nota de resolución: qué se hizo. La exige terminar el ticket.")]
        string? resolucion = null,
        [Description("Hash del commit que lo soluciona (7 a 40 caracteres hexadecimales).")]
        string? commit = null,
        [Description("Motivo de la reapertura. Lo exige reabrir un ticket terminado.")]
        string? motivo = null,
        CancellationToken cancelacion = default)
    {
        var solicitud = new TransicionSolicitud(estadoDestino, resolucion, commit, motivo);
        var ticket = await cliente.CambiarEstadoAsync(clave, solicitud, cancelacion);
        return Formato.Cambio("Estado cambiado.", ticket);
    }
}
