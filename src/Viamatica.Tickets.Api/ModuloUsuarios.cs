using Viamatica.Tickets.Api.Datos;
using Viamatica.Tickets.Dominio.Puertos;
using Viamatica.Tickets.Dominio.Servicios;

namespace Viamatica.Tickets.Api;

public static class ModuloUsuarios
{
    public static IServiceCollection AddModuloUsuarios(this IServiceCollection servicios)
    {
        servicios.AddScoped<IRepositorioUsuarios, RepositorioUsuariosEf>();
        servicios.AddScoped<ServicioUsuarios>();
        return servicios;
    }
}
