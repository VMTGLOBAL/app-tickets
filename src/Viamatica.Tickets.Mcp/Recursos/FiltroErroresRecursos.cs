using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Viamatica.Tickets.Mcp.Recursos;

/// <summary>
/// Un recurso no tiene resultado de error: el mensaje viaja como error del protocolo.
/// Sin este filtro, el SDK responde con un texto genérico.
/// </summary>
public static class FiltroErroresRecursos
{
    public static McpRequestHandler<ReadResourceRequestParams, ReadResourceResult> Aplicar(
        McpRequestHandler<ReadResourceRequestParams, ReadResourceResult> siguiente) =>
        async (solicitud, cancelacion) =>
        {
            try
            {
                return await siguiente(solicitud, cancelacion);
            }
            catch (ErrorTickets error)
            {
                throw new McpProtocolException(error.Message, McpErrorCode.InternalError);
            }
        };
}
