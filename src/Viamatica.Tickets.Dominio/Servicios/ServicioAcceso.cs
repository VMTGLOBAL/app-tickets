namespace Viamatica.Tickets.Dominio.Servicios;

/// <summary>Ingresar, salir, identificar al dueño de un token y cambiar la propia clave.</summary>
public class ServicioAcceso(
    IRepositorioUsuarios usuarios,
    IRepositorioTokens tokens,
    IProtectorClaves protector,
    IGeneradorTokens generador)
{
    private const string CredencialesIncorrectas = "Alias o clave incorrectos.";
    private const string TokenNoValido = "El token no es válido o venció. Vuelve a ingresar.";

    /// <summary>Reglas R20 y R22.</summary>
    public async Task<IngresoDto> IngresarAsync(string? alias, string? clave, DateTime fecha)
    {
        var usuario = await usuarios.BuscarPorAliasAsync((alias ?? "").Trim().ToLowerInvariant());
        // Se verifica siempre, exista o no el alias: el tiempo de respuesta no debe delatarlo.
        var coincide = protector.Verificar(clave ?? "", usuario?.HashClave ?? "");
        if (usuario is null || !usuario.PuedeIngresar || !coincide) throw new NoAutenticado(CredencialesIncorrectas);

        var enClaro = generador.Generar();
        var token = TokenAcceso.DeSesion(usuario.Id, enClaro, generador.Hash(enClaro), fecha);
        await tokens.AgregarAsync(token);
        var sesion = new UsuarioSesion(usuario.Alias, usuario.Nombre, usuario.EsAdministrador);
        return new IngresoDto(enClaro, token.ExpiraEl!.Value, sesion);
    }

    /// <summary>Regla R19: da quién actúa, o lanza <see cref="NoAutenticado"/>.</summary>
    public async Task<Actor> IdentificarAsync(string? enClaro, DateTime fecha)
    {
        if (string.IsNullOrWhiteSpace(enClaro))
        {
            throw new NoAutenticado("Falta el token: ingresa o envía la cabecera Authorization: Bearer.");
        }

        var token = await tokens.BuscarPorHashAsync(generador.Hash(enClaro));
        if (token is null || !token.EstaVigente(fecha)) throw new NoAutenticado(TokenNoValido);
        var usuario = await usuarios.BuscarPorIdAsync(token.UsuarioId);
        if (usuario is not { Activo: true }) throw new NoAutenticado(TokenNoValido);

        if (token.RegistrarUso(fecha)) await tokens.GuardarAsync(token);
        return new Actor(
            usuario.Id, usuario.Alias, usuario.Nombre, usuario.EsAdministrador, token.Nombre, token.Id, token.Tipo);
    }

    /// <summary>Regla R22.</summary>
    public async Task SalirAsync(Actor actor)
    {
        if (actor.TipoToken != TipoToken.Sesion)
        {
            throw new ErrorDominio("Salir cierra una sesión. Un token personal se revoca desde tu perfil.");
        }

        var token = await tokens.BuscarPorIdAsync(actor.TokenId) ?? throw new NoAutenticado(TokenNoValido);
        token.Revocar();
        await tokens.GuardarAsync(token);
    }

    /// <summary>Regla R25: cierra las demás sesiones; los tokens personales siguen vigentes.</summary>
    public async Task CambiarClaveAsync(CambiarClaveSolicitud solicitud, Actor actor)
    {
        var usuario = await usuarios.UsuarioParaEditarAsync(actor.Alias);
        // No es un 401: quien ya ingresó no debe perder su sesión por equivocarse aquí.
        if (!protector.Verificar(solicitud.ClaveActual ?? "", usuario.HashClave))
        {
            throw new ErrorDominio("La clave actual no es correcta.");
        }

        var nueva = Usuario.ValidarClave(solicitud.ClaveNueva);
        // Primero se cierran las otras sesiones: si guardar fallara, no queda ninguna abierta de más.
        await tokens.RevocarDeUsuarioAsync(usuario.Id, TipoToken.Sesion, actor.TokenId);
        usuario.AsignarClave(protector.Proteger(nueva));
        await usuarios.GuardarAsync(usuario);
    }
}
