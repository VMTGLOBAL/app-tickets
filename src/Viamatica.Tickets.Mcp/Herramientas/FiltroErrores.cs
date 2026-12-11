using System.Text.Json;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Viamatica.Tickets.Mcp.Herramientas;

/// <summary>
/// Devuelve un <see cref="ErrorTickets"/> como resultado de error con su mensaje tal cual.
/// Sin este filtro, el SDK no entrega al modelo el mensaje de la excepción.
/// </summary>
public static class FiltroErrores
{
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> Aplicar(
        McpRequestHandler<CallToolRequestParams, CallToolResult> siguiente) =>
        async (solicitud, cancelacion) =>
        {
            try
            {
                return await siguiente(solicitud, cancelacion);
            }
            catch (ErrorTickets error)
            {
                return Fallo(error.Message);
            }
            catch (JsonException)
            {
                // El SDK no pudo convertir un argumento; la respuesta ilegible la atrapa ClienteTickets.
                return Fallo("Un parámetro tiene un valor no válido. Usa uno de los que admite la herramienta.");
            }
        };

    private static CallToolResult Fallo(string mensaje) =>
        new() { IsError = true, Content = [new TextContentBlock { Text = mensaje }] };
}
