using System.ComponentModel;
using ModelContextProtocol.Server;
using Viamatica.Tickets.Dominio;

namespace Viamatica.Tickets.Mcp.Herramientas;

/// <summary>Herramientas de solo lectura sobre los tickets.</summary>
[McpServerToolType]
public sealed class HerramientasConsulta(ClienteTickets cliente)
{
    private const int Resultados = 50;

    [McpServerTool(Name = "mis_tickets", Title = "Mis tickets", ReadOnly = true)]
    [Description("Lista los tickets sin terminar asignados a la persona que usa el servidor, por prioridad "
        + "y antigüedad. Úsala para saber qué tiene pendiente o qué conviene atender primero.")]
    public async Task<string> MisTicketsAsync(CancellationToken cancelacion) =>
        Formato.Lista(await cliente.MisTicketsAsync(cancelacion), "No tienes tickets pendientes.");

    [McpServerTool(Name = "buscar_tickets", Title = "Buscar tickets", ReadOnly = true)]
    [Description("Busca tickets de cualquier persona, los actualizados más recientes primero. Úsala para "
        + "encontrar un ticket sin saber su clave, revisar un proyecto o comprobar que un error no esté ya "
        + "reportado. Los filtros se combinan; sin ninguno trae los más recientes.")]
    public async Task<string> BuscarTicketsAsync(
        [Description("Clave del proyecto, por ejemplo VIA.")] string? proyecto = null,
        [Description("Texto a buscar en la clave, el título y la descripción.")] string? texto = null,
        [Description("Nombre exacto del estado en el flujo del proyecto.")] string? estado = null,
        [Description("Prioridad del ticket.")] Prioridad? prioridad = null,
        [Description("Alias de la persona responsable, «yo» o «ninguno» (sin responsable).")]
        string? responsable = null,
        CancellationToken cancelacion = default)
    {
        var filtro = new FiltroTickets(
            Proyecto: proyecto,
            Texto: texto,
            Estado: estado,
            Prioridad: prioridad,
            Responsable: responsable,
            Tamano: Resultados);

        return Formato.Pagina(await cliente.BuscarTicketsAsync(filtro, cancelacion));
    }

    [McpServerTool(Name = "ver_ticket", Title = "Ver ticket", ReadOnly = true)]
    [Description("Muestra un ticket completo: descripción, últimos comentarios y transiciones disponibles "
        + "con lo que exige cada una. Úsala antes de trabajar en un ticket o de cambiarlo.")]
    public async Task<string> VerTicketAsync(
        [Description("Clave del ticket, por ejemplo VIA-12.")] string clave,
        CancellationToken cancelacion) =>
        Formato.Detalle(await cliente.VerTicketAsync(clave, cancelacion));
}
