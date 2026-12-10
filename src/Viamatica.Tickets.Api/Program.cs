using Viamatica.Tickets.Api;
using Viamatica.Tickets.Api.Acceso;
using Viamatica.Tickets.Api.Datos;
using Viamatica.Tickets.Api.Endpoints;
using Viamatica.Tickets.Api.Errores;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddModuloDatos(builder.Configuration)
    .AddModuloUsuarios()
    .AddModuloAcceso()
    .AddModuloProyectos()
    .AddModuloTickets()
    .AddModuloApi();

var app = builder.Build();

app.UseExceptionHandler();
await app.Services.PrepararBaseDeDatosAsync();

app.MapOpenApi();
app.MapInicio();

// El filtro de errores va primero: así los de acceso salen con su código.
var api = app.MapGroup("/api")
    .AddEndpointFilter<FiltroErroresApi>()
    .AddEndpointFilter<FiltroAcceso>();
api.MapAcceso();
api.MapUsuarios();
api.MapProyectos();
api.MapTickets();

app.Run();
