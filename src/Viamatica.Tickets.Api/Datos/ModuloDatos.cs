namespace Viamatica.Tickets.Api.Datos;

public static class ModuloDatos
{
    public static IServiceCollection AddModuloDatos(this IServiceCollection servicios, IConfiguration configuracion)
    {
        servicios.AddDbContext<TicketsDbContext>(o => TicketsDbContext.Configurar(o, configuracion));
        servicios.AddScoped<Sembrador>();
        servicios.AddScoped<SembradorTickets>();
        return servicios;
    }

    /// <summary>Crea las tablas que falten y carga las semillas, antes de atender solicitudes.</summary>
    public static async Task PrepararBaseDeDatosAsync(this IServiceProvider servicios)
    {
        await using var alcance = servicios.CreateAsyncScope();
        await alcance.ServiceProvider.GetRequiredService<TicketsDbContext>().CrearEsquemaAsync();
        await alcance.ServiceProvider.GetRequiredService<Sembrador>().SembrarAsync();
    }
}
