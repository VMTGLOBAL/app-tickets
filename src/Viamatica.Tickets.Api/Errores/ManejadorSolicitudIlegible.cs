using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Viamatica.Tickets.Dominio;

namespace Viamatica.Tickets.Api.Errores;

/// <summary>
/// JSON mal formado, campos que faltan o valores que no existen: fallan antes de llegar al
/// endpoint, donde <see cref="FiltroErroresApi"/> no alcanza.
/// </summary>
public class ManejadorSolicitudIlegible : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception excepcion, CancellationToken cancelacion)
    {
        if (excepcion is not BadHttpRequestException ilegible) return false;

        var mensaje = "No se pudo leer la solicitud. Revisa que estén los campos obligatorios y que sus valores sean válidos.";
        if (ilegible.InnerException is JsonException { Path: { Length: > 1 } campo })
        {
            mensaje += $" El problema está en «{campo}».";
        }

        contexto.Response.StatusCode = ilegible.StatusCode;
        await contexto.Response.WriteAsJsonAsync(new RespuestaError(mensaje), cancelacion);
        return true;
    }
}
