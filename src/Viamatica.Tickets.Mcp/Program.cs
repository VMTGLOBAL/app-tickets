using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Viamatica.Tickets.Mcp;
using Viamatica.Tickets.Mcp.Herramientas;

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
    .WithRequestFilters(filtros => filtros.AddCallToolFilter(FiltroErrores.Aplicar));

await constructor.Build().RunAsync();

static HttpClient CrearHttp(string? urlBase, string? token)
{
    var url = string.IsNullOrWhiteSpace(urlBase) ? "http://localhost:5180" : urlBase.Trim();
    var http = new HttpClient
    {
        BaseAddress = new Uri($"{url.TrimEnd('/')}/api/"),
        Timeout = TimeSpan.FromSeconds(30)
    };

    // Sin token el servidor arranca igual; ClienteTickets explica cómo configurarlo.
    if (!string.IsNullOrWhiteSpace(token))
    {
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
    }

    return http;
}
