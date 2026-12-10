using Viamatica.Tickets.Api.Datos;
using Viamatica.Tickets.Dominio.Puertos;
using Viamatica.Tickets.Dominio.Servicios;

namespace Viamatica.Tickets.Api;

public static class ModuloProyectos
{
    public static IServiceCollection AddModuloProyectos(this IServiceCollection servicios)
    {
        servicios.AddScoped<IConsultaProyectos, RepositorioProyectosEf>();
        servicios.AddScoped<IRepositorioProyectos, RepositorioProyectosEf>();
        servicios.AddScoped<ServicioProyectos>();
        servicios.AddScoped<ServicioFlujo>();
        servicios.AddScoped<ServicioTablero>();
        return servicios;
    }
}
