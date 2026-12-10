namespace Viamatica.Tickets.Pruebas;

public class ServicioAccesoPruebas
{
    private const string Incorrectas = "Alias o clave incorrectos.";
    private const string NoValido = "El token no es válido o venció. Vuelve a ingresar.";
    private const string ClaveNueva = "otra-clave-de-prueba";

    private readonly Escenario _escenario = new();
    private ServicioAcceso Servicio => _escenario.ServicioAcceso;

    private Task<IngresoDto> IngresarAsync(string alias = "mcedeno", string clave = Escenario.ClaveDePrueba) =>
        Servicio.IngresarAsync(alias, clave, Escenario.Fecha);

    private async Task<string> CrearPersonalAsync(string nombre = "Mi agente") =>
        (await _escenario.ServicioTokens.CrearAsync(
            new CrearTokenSolicitud(nombre), _escenario.ActorPersona, Escenario.Fecha)).Token;

    private async Task<NoAutenticado> RechazadoAsync(string token, DateTime? fecha = null) =>
        await Assert.ThrowsAsync<NoAutenticado>(() => Servicio.IdentificarAsync(token, fecha ?? Escenario.Fecha));

    // R20 y R22

    [Fact]
    public async Task R20_se_ingresa_con_alias_y_clave()
    {
        var ingreso = await Servicio.IngresarAsync(" MCedeno ", Escenario.ClaveDePrueba, Escenario.Fecha);

        Assert.Equal(("mcedeno", "Mateo Cedeño", false),
            (ingreso.Usuario.Alias, ingreso.Usuario.Nombre, ingreso.Usuario.EsAdministrador));
        Assert.NotEmpty(ingreso.Token);
    }

    [Theory]
    [InlineData("nadie", Escenario.ClaveDePrueba)]
    [InlineData("mcedeno", "clave-equivocada")]
    [InlineData("exsocio", Escenario.ClaveDePrueba)]
    public async Task R20_cualquier_fallo_al_ingresar_responde_lo_mismo(string alias, string clave)
    {
        var error = await Assert.ThrowsAsync<NoAutenticado>(() => IngresarAsync(alias, clave));

        Assert.Equal(Incorrectas, error.Message);
        Assert.Empty(_escenario.Tokens.Tokens);
        // La clave se verifica también cuando el alias no existe.
        Assert.Equal(1, _escenario.Protector.Verificaciones);
    }

    [Fact]
    public async Task R20_un_usuario_sin_clave_no_ingresa()
    {
        _escenario.Persona.HashClave = "";

        var error = await Assert.ThrowsAsync<NoAutenticado>(() => IngresarAsync(clave: ""));

        Assert.Equal(Incorrectas, error.Message);
    }

    [Fact]
    public async Task R22_la_sesion_vence_a_las_12_horas()
    {
        var ingreso = await IngresarAsync();

        var casi = await Servicio.IdentificarAsync(ingreso.Token, Escenario.Fecha.AddHours(12).AddSeconds(-1));
        var error = await RechazadoAsync(ingreso.Token, Escenario.Fecha.AddHours(12));

        Assert.Equal(Escenario.Fecha.AddHours(12), ingreso.ExpiraEl);
        Assert.Equal("mcedeno", casi.Alias);
        Assert.Equal(NoValido, error.Message);
    }

    [Fact]
    public async Task R22_salir_revoca_la_sesion()
    {
        var token = (await IngresarAsync()).Token;
        var actor = await Servicio.IdentificarAsync(token, Escenario.Fecha);

        await Servicio.SalirAsync(actor);

        Assert.Equal(NoValido, (await RechazadoAsync(token)).Message);
    }

    [Fact]
    public async Task R22_salir_no_revoca_un_token_personal()
    {
        var token = await CrearPersonalAsync();
        var actor = await Servicio.IdentificarAsync(token, Escenario.Fecha);

        var error = await Assert.ThrowsAsync<ErrorDominio>(() => Servicio.SalirAsync(actor));

        Assert.Equal("Salir cierra una sesión. Un token personal se revoca desde tu perfil.", error.Message);
        await Servicio.IdentificarAsync(token, Escenario.Fecha);
    }

    // R19 y R24

    [Fact]
    public async Task R19_un_token_valido_identifica_a_su_dueno_y_su_via()
    {
        var token = await CrearPersonalAsync("Prueba MCP");

        var actor = await Servicio.IdentificarAsync(token, Escenario.Fecha);

        Assert.Equal((_escenario.Persona.Id, "mcedeno", "Prueba MCP", TipoToken.Personal),
            (actor.UsuarioId, actor.Alias, actor.Via, actor.TipoToken));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task R19_sin_token_no_se_entra(string token)
    {
        Assert.Equal("Falta el token: ingresa o envía la cabecera Authorization: Bearer.",
            (await RechazadoAsync(token)).Message);
    }

    [Fact]
    public async Task R19_un_token_desconocido_no_vale()
    {
        Assert.Equal(NoValido, (await RechazadoAsync("inventado")).Message);
    }

    [Fact]
    public async Task R19_un_token_revocado_no_vale()
    {
        var token = (await IngresarAsync()).Token;
        _escenario.Tokens.Tokens[0].Revocar();

        Assert.Equal(NoValido, (await RechazadoAsync(token)).Message);
    }

    [Fact]
    public async Task R19_el_token_de_un_usuario_inactivo_no_vale()
    {
        var token = (await IngresarAsync()).Token;
        _escenario.Persona.Activo = false;

        Assert.Equal(NoValido, (await RechazadoAsync(token)).Message);
    }

    [Fact]
    public async Task El_ultimo_uso_se_guarda_como_mucho_cada_5_minutos()
    {
        var token = (await IngresarAsync()).Token;

        await Servicio.IdentificarAsync(token, Escenario.Fecha);
        await Servicio.IdentificarAsync(token, Escenario.Fecha.AddMinutes(4));
        await Servicio.IdentificarAsync(token, Escenario.Fecha.AddMinutes(5));

        Assert.Equal(2, _escenario.Tokens.Guardados);
        Assert.Equal(Escenario.Fecha.AddMinutes(5), _escenario.Tokens.Tokens[0].UltimoUsoEl);
    }

    [Fact]
    public async Task El_token_en_claro_no_se_guarda()
    {
        var token = (await IngresarAsync()).Token;

        var guardado = Assert.Single(_escenario.Tokens.Tokens);

        Assert.NotEqual(token, guardado.Hash);
        Assert.Equal(token[..8], guardado.Prefijo);
    }

    // R25

    [Fact]
    public async Task R25_cambiar_la_clave_cierra_las_demas_sesiones_y_conserva_los_personales()
    {
        var otra = (await IngresarAsync()).Token;
        var actual = (await IngresarAsync()).Token;
        var personal = await CrearPersonalAsync();
        var actor = await Servicio.IdentificarAsync(actual, Escenario.Fecha);

        await Servicio.CambiarClaveAsync(new CambiarClaveSolicitud(Escenario.ClaveDePrueba, ClaveNueva), actor);

        await RechazadoAsync(otra);
        await Servicio.IdentificarAsync(actual, Escenario.Fecha);
        await Servicio.IdentificarAsync(personal, Escenario.Fecha);
        await IngresarAsync(clave: ClaveNueva);
        await Assert.ThrowsAsync<NoAutenticado>(() => IngresarAsync());
    }

    [Fact]
    public async Task R25_cambiar_la_clave_exige_la_actual()
    {
        var solicitud = new CambiarClaveSolicitud("clave-equivocada", ClaveNueva);

        var error = await Assert.ThrowsAsync<ErrorDominio>(
            () => Servicio.CambiarClaveAsync(solicitud, _escenario.ActorPersona));

        Assert.Equal("La clave actual no es correcta.", error.Message);
        Assert.Equal(0, _escenario.Usuarios.Guardados);
    }

    [Fact]
    public async Task R21_la_clave_nueva_tambien_tiene_al_menos_8_caracteres()
    {
        var solicitud = new CambiarClaveSolicitud(Escenario.ClaveDePrueba, "corta");

        var error = await Assert.ThrowsAsync<ErrorDominio>(
            () => Servicio.CambiarClaveAsync(solicitud, _escenario.ActorPersona));

        Assert.Equal("La clave debe tener al menos 8 caracteres.", error.Message);
    }
}
