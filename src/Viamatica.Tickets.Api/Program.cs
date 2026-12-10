using Viamatica.Tickets.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapInicio();

app.Run();
