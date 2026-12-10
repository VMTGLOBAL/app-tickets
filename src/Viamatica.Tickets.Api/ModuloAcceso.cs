using Viamatica.Tickets.Api.Datos;
using Viamatica.Tickets.Api.Seguridad;
using Viamatica.Tickets.Dominio.Puertos;
using Viamatica.Tickets.Dominio.Servicios;

namespace Viamatica.Tickets.Api;

public static class ModuloAcceso
{
    public static IServiceCollection AddModuloAcceso(this IServiceCollection servicios)
    {
        servicios.AddScoped<IRepositorioTokens, RepositorioTokensEf>();
        servicios.AddScoped<IProtectorClaves, ProtectorClavesPbkdf2>();
        servicios.AddScoped<IGeneradorTokens, GeneradorTokens>();
        servicios.AddScoped<ServicioAcceso>();
        servicios.AddScoped<ServicioTokens>();
        return servicios;
    }
}
