using Viamatica.Tickets.Api.Datos;
using Viamatica.Tickets.Dominio.Puertos;
using Viamatica.Tickets.Dominio.Servicios;

namespace Viamatica.Tickets.Api;

public static class ModuloTickets
{
    public static IServiceCollection AddModuloTickets(this IServiceCollection servicios)
    {
        servicios.AddScoped<IConsultaTickets, RepositorioTicketsEf>();
        servicios.AddScoped<IRepositorioTickets, RepositorioTicketsEf>();
        servicios.AddScoped<ServicioTickets>();
        servicios.AddScoped<ServicioTransiciones>();
        servicios.AddScoped<ServicioComentarios>();
        return servicios;
    }
}
