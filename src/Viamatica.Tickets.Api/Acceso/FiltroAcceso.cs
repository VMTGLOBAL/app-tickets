using Viamatica.Tickets.Dominio.Servicios;

namespace Viamatica.Tickets.Api.Acceso;

/// <summary>Regla R19: exige <c>Authorization: Bearer</c> y deja el actor en la solicitud.</summary>
public class FiltroAcceso : IEndpointFilter
{
    private const string Esquema = "Bearer ";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext contexto, EndpointFilterDelegate siguiente)
    {
        var http = contexto.HttpContext;
        if (http.GetEndpoint()?.Metadata.GetMetadata<PermitirSinToken>() is null)
        {
            var acceso = http.RequestServices.GetRequiredService<ServicioAcceso>();
            http.GuardarActor(await acceso.IdentificarAsync(Token(http.Request), DateTime.UtcNow));
        }

        return await siguiente(contexto);
    }

    private static string? Token(HttpRequest solicitud)
    {
        var cabecera = solicitud.Headers.Authorization.ToString();
        return cabecera.StartsWith(Esquema, StringComparison.OrdinalIgnoreCase)
            ? cabecera[Esquema.Length..].Trim()
            : null;
    }
}
