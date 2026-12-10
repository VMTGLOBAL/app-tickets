using Viamatica.Tickets.Api;
using Viamatica.Tickets.Api.Datos;
using Viamatica.Tickets.Api.Endpoints;
using Viamatica.Tickets.Api.Errores;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddModuloDatos(builder.Configuration)
    .AddModuloUsuarios()
    .AddModuloProyectos()
    .AddModuloTickets()
    .AddModuloApi();

var app = builder.Build();

app.UseExceptionHandler();
await app.Services.PrepararBaseDeDatosAsync();

app.MapOpenApi();
app.MapInicio();

var api = app.MapGroup("/api").AddEndpointFilter<FiltroErroresApi>();
api.MapUsuarios();
api.MapProyectos();
api.MapTickets();

app.Run();
