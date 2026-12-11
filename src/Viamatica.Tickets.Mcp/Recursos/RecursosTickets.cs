using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Viamatica.Tickets.Mcp.Recursos;

/// <summary>Datos que la persona adjunta a la conversación.</summary>
[McpServerResourceType]
public sealed class RecursosTickets(ClienteTickets cliente)
{
    private const string Markdown = "text/markdown";

    [McpServerResource(
        UriTemplate = "tickets://proyectos", Name = "proyectos", Title = "Proyectos", MimeType = Markdown)]
    [Description("Los proyectos con su conteo de tickets por categoría de estado.")]
    public async Task<string> ProyectosAsync(CancellationToken cancelacion) =>
        Formato.Proyectos(await cliente.ProyectosAsync(cancelacion));

    [McpServerResource(
        UriTemplate = "tickets://proyectos/{clave}/flujo", Name = "flujo_proyecto",
        Title = "Flujo de un proyecto", MimeType = Markdown)]
    [Description("Estados y transiciones de un proyecto. La clave es la del proyecto, por ejemplo VIA.")]
    public async Task<string> FlujoAsync(string clave, CancellationToken cancelacion) =>
        Formato.Flujo(clave, await cliente.FlujoAsync(clave, cancelacion));

    [McpServerResource(
        UriTemplate = "tickets://ticket/{clave}", Name = "ticket", Title = "Ticket", MimeType = Markdown)]
    [Description("Un ticket completo, con comentarios e historial. La clave es la del ticket, por ejemplo VIA-12.")]
    public async Task<string> TicketAsync(string clave, CancellationToken cancelacion) =>
        Formato.Completo(await cliente.VerTicketAsync(clave, cancelacion));
}
