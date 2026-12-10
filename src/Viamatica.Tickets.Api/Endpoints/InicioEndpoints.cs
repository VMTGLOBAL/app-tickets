namespace Viamatica.Tickets.Api.Endpoints;

public static class InicioEndpoints
{
    public static IEndpointRouteBuilder MapInicio(this IEndpointRouteBuilder rutas)
    {
        rutas.MapGet("/", () => "VIAMATICA Tickets API")
            .WithName("Inicio")
            .WithSummary("Identifica la API.");
        return rutas;
    }
}
