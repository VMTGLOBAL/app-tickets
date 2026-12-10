using Viamatica.Tickets.Web.Components;
using Viamatica.Tickets.Web.Servicios;

var builder = WebApplication.CreateBuilder(args);

// El límite de fábrica (32 KB) corta la conexión al pegar un texto largo, y el texto se pierde sin aviso.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddHubOptions(o => o.MaximumReceiveMessageSize = 256 * 1024);

var urlApi = builder.Configuration["Api:UrlBase"] ?? "http://localhost:5180";
// La sesión usa ProtectedLocalStorage, que ya registra AddInteractiveServerComponents.
builder.Services.AddScoped<SesionActual>();
builder.Services.AddHttpClient<ApiCliente>(http => http.BaseAddress = new Uri(urlApi.TrimEnd('/') + "/"));

var app = builder.Build();

app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
