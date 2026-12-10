using Viamatica.Tickets.Web.Components;
using Viamatica.Tickets.Web.Servicios;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var urlApi = builder.Configuration["Api:UrlBase"] ?? "http://localhost:5180";
builder.Services.AddScoped<SesionActual>();
builder.Services.AddHttpClient<ApiCliente>(http => http.BaseAddress = new Uri(urlApi.TrimEnd('/') + "/"));

var app = builder.Build();

app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
