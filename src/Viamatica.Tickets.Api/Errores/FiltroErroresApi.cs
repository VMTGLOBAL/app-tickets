using Viamatica.Tickets.Dominio;
using Viamatica.Tickets.Dominio.Errores;

namespace Viamatica.Tickets.Api.Errores;

/// <summary>Convierte los errores del Dominio en la respuesta HTTP del contrato.</summary>
public class FiltroErroresApi : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext contexto, EndpointFilterDelegate siguiente)
    {
        try
        {
            return await siguiente(contexto);
        }
        catch (ErrorDominio error)
        {
            return Responder(error.Message, StatusCodes.Status400BadRequest);
        }
        catch (NoEncontrado error)
        {
            return Responder(error.Message, StatusCodes.Status404NotFound);
        }
        catch (NoAutenticado error)
        {
            return Responder(error.Message, StatusCodes.Status401Unauthorized);
        }
        catch (NoAutorizado error)
        {
            return Responder(error.Message, StatusCodes.Status403Forbidden);
        }
    }

    private static IResult Responder(string mensaje, int codigo) =>
        Results.Json(new RespuestaError(mensaje), statusCode: codigo);
}
