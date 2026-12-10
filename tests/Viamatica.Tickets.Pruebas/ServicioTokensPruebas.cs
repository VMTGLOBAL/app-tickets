namespace Viamatica.Tickets.Pruebas;

public class ServicioTokensPruebas
{
    private readonly Escenario _escenario = new();
    private ServicioTokens Servicio => _escenario.ServicioTokens;
    private Actor Actor => _escenario.ActorPersona;

    private Task<TokenCreadoDto> CrearAsync(string nombre = "Mi agente", Actor? actor = null) =>
        Servicio.CrearAsync(new CrearTokenSolicitud(nombre), actor ?? Actor, Escenario.Fecha);

    [Theory]
    [InlineData("MCP")]
    [InlineData("MCP en Claude Code, en el portátil nuevo")]
    public async Task R23_un_token_personal_lleva_un_nombre_de_3_a_40_caracteres(string nombre)
    {
        var creado = await CrearAsync(nombre);

        Assert.Equal(nombre, creado.Nombre);
        Assert.Null(Assert.Single(_escenario.Tokens.Tokens).ExpiraEl);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("MCP en Claude Code, en el portátil nuevos")]
    public async Task R23_un_nombre_fuera_de_ese_largo_se_rechaza(string nombre)
    {
        var error = await Assert.ThrowsAsync<ErrorDominio>(() => CrearAsync(nombre));

        Assert.Equal("El nombre del token debe tener de 3 a 40 caracteres.", error.Message);
    }

    [Theory]
    [InlineData("sesión web")]
    [InlineData("Semilla")]
    public async Task Un_token_personal_no_puede_hacerse_pasar_por_la_web_ni_por_la_semilla(string nombre)
    {
        var error = await Assert.ThrowsAsync<ErrorDominio>(() => CrearAsync(nombre));

        Assert.Equal($"«{nombre}» está reservado: elige otro nombre para el token.", error.Message);
    }

    [Fact]
    public async Task R23_no_hay_sexto_token_activo()
    {
        for (var i = 1; i <= 5; i++) await CrearAsync($"Agente {i}");

        var error = await Assert.ThrowsAsync<ErrorDominio>(() => CrearAsync("Agente 6"));

        Assert.Equal("Ya tienes 5 tokens personales activos. Revoca uno antes de crear otro.", error.Message);
        Assert.Equal(5, _escenario.Tokens.Tokens.Count);
    }

    [Fact]
    public async Task R23_revocar_deja_sitio_para_otro()
    {
        for (var i = 1; i <= 5; i++) await CrearAsync($"Agente {i}");

        await Servicio.RevocarAsync(_escenario.Tokens.Tokens[0].Id, Actor);
        await CrearAsync("Agente 6");

        Assert.Equal(5, (await Servicio.ListarAsync(Actor)).Count);
    }

    [Fact]
    public async Task La_lista_muestra_el_prefijo_pero_nunca_el_token()
    {
        var creado = await CrearAsync();

        var listado = Assert.Single(await Servicio.ListarAsync(Actor));

        Assert.Equal((creado.Id, "Mi agente", creado.Token[..8]), (listado.Id, listado.Nombre, listado.Prefijo));
        Assert.DoesNotContain(
            typeof(TokenPersonalDto).GetProperties(), p => p.Name is "Token" or "Hash");
    }

    [Fact]
    public async Task La_lista_no_incluye_las_sesiones()
    {
        await _escenario.ServicioAcceso.IngresarAsync("mcedeno", Escenario.ClaveDePrueba, Escenario.Fecha);

        Assert.Empty(await Servicio.ListarAsync(Actor));
    }

    [Fact]
    public async Task R23_nadie_revoca_el_token_de_otro()
    {
        var creado = await CrearAsync();

        var error = await Assert.ThrowsAsync<NoEncontrado>(
            () => Servicio.RevocarAsync(creado.Id, _escenario.ActorAdmin));

        Assert.Equal("No existe ese token.", error.Message);
        Assert.False(_escenario.Tokens.Tokens[0].Revocado);
    }

    [Fact]
    public async Task Un_token_personal_no_puede_crear_otros()
    {
        var agente = Actor with { TipoToken = TipoToken.Personal };

        var error = await Assert.ThrowsAsync<ErrorDominio>(() => CrearAsync(actor: agente));

        Assert.Equal("Un token personal no puede crear otros: ingresa con tu alias y tu clave.", error.Message);
        Assert.Empty(_escenario.Tokens.Tokens);
    }
}
