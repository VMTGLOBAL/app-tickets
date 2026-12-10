namespace Viamatica.Tickets.Dominio.Servicios;

/// <summary>Los tokens personales de quien actúa (regla R23).</summary>
public class ServicioTokens(IRepositorioTokens tokens, IGeneradorTokens generador)
{
    public async Task<IReadOnlyList<TokenPersonalDto>> ListarAsync(Actor actor) =>
        [.. (await tokens.ListarPersonalesAsync(actor.UsuarioId))
            .OrderByDescending(t => t.CreadoEl)
            .ThenByDescending(t => t.Id)
            .Select(t => new TokenPersonalDto(t.Id, t.Nombre, t.Prefijo, t.CreadoEl, t.UltimoUsoEl))];

    /// <summary>La única vez que el token sale en claro.</summary>
    public async Task<TokenCreadoDto> CrearAsync(CrearTokenSolicitud solicitud, Actor actor, DateTime fecha)
    {
        // Si un token filtrado pudiera crear otros, revocarlo no bastaría.
        if (actor.TipoToken != TipoToken.Sesion)
        {
            throw new ErrorDominio("Un token personal no puede crear otros: ingresa con tu alias y tu clave.");
        }

        if ((await tokens.ListarPersonalesAsync(actor.UsuarioId)).Count >= TokenAcceso.MaximoActivos)
        {
            throw new ErrorDominio("Ya tienes 5 tokens personales activos. Revoca uno antes de crear otro.");
        }

        var enClaro = generador.Generar();
        var token = TokenAcceso.Personal(
            actor.UsuarioId, solicitud.Nombre, enClaro, generador.Hash(enClaro), fecha);
        await tokens.AgregarAsync(token);
        return new TokenCreadoDto(token.Id, token.Nombre, token.Prefijo, enClaro);
    }

    public async Task RevocarAsync(int id, Actor actor)
    {
        var token = await tokens.BuscarPorIdAsync(id);
        // Uno ajeno responde igual que uno que no existe.
        if (token is null || token.UsuarioId != actor.UsuarioId
            || token.Tipo != TipoToken.Personal || token.Revocado)
        {
            throw new NoEncontrado("No existe ese token.");
        }

        token.Revocar();
        await tokens.GuardarAsync(token);
    }
}
