using System.Text.Json.Serialization;
using Viamatica.Tickets.Api.Errores;

namespace Viamatica.Tickets.Api;

/// <summary>Lo común a todas las rutas: formato JSON, errores y OpenAPI.</summary>
public static class ModuloApi
{
    public static IServiceCollection AddModuloApi(this IServiceCollection servicios)
    {
        servicios.ConfigureHttpJsonOptions(o =>
        {
            o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
            o.SerializerOptions.RespectRequiredConstructorParameters = true;
        });
        // Sin esto, fuera de desarrollo un cuerpo ilegible responde 400 sin mensaje.
        servicios.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);
        servicios.AddExceptionHandler<ManejadorSolicitudIlegible>();
        servicios.AddProblemDetails();
        servicios.AddOpenApi();
        return servicios;
    }
}
