using Viamatica.Tickets.Dominio;

namespace Viamatica.Tickets.Api.Acceso;

public static class ExtensionesActor
{
    private static readonly object Llave = new();

    /// <summary>Quien hace la solicitud, según <see cref="FiltroAcceso"/>.</summary>
    public static Actor Actor(this HttpContext http) =>
        http.Items[Llave] as Actor
        ?? throw new InvalidOperationException("La ruta no pasó por FiltroAcceso: no hay actor.");

    public static void GuardarActor(this HttpContext http, Actor actor) => http.Items[Llave] = actor;
}
