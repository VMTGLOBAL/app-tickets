namespace Viamatica.Tickets.Dominio;

/// <summary>Quién actúa y con qué token. Lo arma <c>ServicioAcceso</c> a partir del token.</summary>
/// <param name="Via">Nombre del token: queda en el historial y en los comentarios (regla R24).</param>
public record Actor(
    int UsuarioId, string Alias, string Nombre, bool EsAdministrador, string Via, int TokenId, TipoToken TipoToken)
{
    private const string Yo = "yo";

    /// <summary>Regla R26.</summary>
    public void ExigirAdministrador()
    {
        if (!EsAdministrador) throw new NoAutorizado("Solo un administrador puede hacer esto.");
    }

    /// <summary>Cambia «yo» por el alias de quien actúa; cualquier otro valor queda igual.</summary>
    public string? AliasDe(string? responsable) =>
        string.Equals(responsable?.Trim(), Yo, StringComparison.OrdinalIgnoreCase) ? Alias : responsable;
}
