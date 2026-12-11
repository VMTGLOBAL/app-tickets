using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Viamatica.Tickets.Mcp.Herramientas;

/// <summary>Herramientas de solo lectura sobre los tickets.</summary>
[McpServerToolType]
public sealed class HerramientasConsulta(ClienteTickets cliente)
{
    [McpServerTool(Name = "mis_tickets", Title = "Mis tickets", ReadOnly = true)]
    [Description("Lista los tickets sin terminar asignados a la persona que usa el servidor, por prioridad "
        + "y antigüedad. Úsala para saber qué tiene pendiente o qué conviene atender primero.")]
    public async Task<string> MisTicketsAsync(CancellationToken cancelacion) =>
        Formato.Lista(await cliente.MisTicketsAsync(cancelacion), "No tienes tickets pendientes.");

    [McpServerTool(Name = "ver_ticket", Title = "Ver ticket", ReadOnly = true)]
    [Description("Muestra un ticket completo: descripción, últimos comentarios y transiciones disponibles "
        + "con lo que exige cada una. Úsala antes de trabajar en un ticket o de cambiarlo.")]
    public async Task<string> VerTicketAsync(
        [Description("Clave del ticket, por ejemplo VIA-12.")] string clave,
        CancellationToken cancelacion) =>
        Formato.Detalle(await cliente.VerTicketAsync(clave, cancelacion));
}
