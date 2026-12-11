using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Viamatica.Tickets.Mcp;
using Viamatica.Tickets.Mcp.Herramientas;
using Viamatica.Tickets.Mcp.Prompts;
using Viamatica.Tickets.Mcp.Recursos;

var constructor = Host.CreateApplicationBuilder(args);

// La salida estándar es el protocolo: todos los logs van a la salida de error.
constructor.Logging.ClearProviders();
constructor.Logging.AddConsole(opciones => opciones.LogToStandardErrorThreshold = LogLevel.Trace);

constructor.Services.AddSingleton(_ => CrearHttp(
    Environment.GetEnvironmentVariable("TICKETS_API_URL"),
    Environment.GetEnvironmentVariable("TICKETS_TOKEN")));
constructor.Services.AddSingleton<ClienteTickets>();

constructor.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<HerramientasConsulta>()
    .WithTools<HerramientasCambio>()
    .WithResources<RecursosTickets>()
    .WithPrompts<PromptsTickets>()
    .WithRequestFilters(filtros => filtros
        .AddCallToolFilter(FiltroErrores.Aplicar)
        .AddReadResourceFilter(FiltroErroresRecursos.Aplicar));

await constructor.Build().RunAsync();

static HttpClient CrearHttp(string? urlBase, string? token)
{
    var http = new HttpClient
    {
        BaseAddress = DireccionApi(urlBase),
        Timeout = TimeSpan.FromSeconds(30)
    };

    // Sin token el servidor arranca igual; ClienteTickets explica cómo configurarlo.
    if (!string.IsNullOrWhiteSpace(token))
    {
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
    }

    return http;
}

// Devuelve null si la dirección no sirve: el servidor arranca y ClienteTickets lo explica.
static Uri? DireccionApi(string? urlBase)
{
    var url = string.IsNullOrWhiteSpace(urlBase) ? "http://localhost:5180" : urlBase.Trim().TrimEnd('/');

    // docs/api.md llama «base» a la dirección con /api: se admite de las dos formas.
    if (url.EndsWith("/api", StringComparison.OrdinalIgnoreCase))
    {
        url = url[..^4];
    }

    return Uri.TryCreate($"{url}/api/", UriKind.Absolute, out var direccion)
        && (direccion.Scheme == Uri.UriSchemeHttp || direccion.Scheme == Uri.UriSchemeHttps)
            ? direccion
            : null;
}
