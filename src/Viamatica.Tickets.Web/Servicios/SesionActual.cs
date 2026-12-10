namespace Viamatica.Tickets.Web.Servicios;

/// <summary>Con qué usuario se actúa. Vive en el circuito: se pierde al recargar la página.</summary>
public class SesionActual
{
    public string? Alias { get; private set; }

    public event Action? Cambio;

    public void Elegir(string? alias)
    {
        Alias = string.IsNullOrWhiteSpace(alias) ? null : alias;
        Cambio?.Invoke();
    }
}
