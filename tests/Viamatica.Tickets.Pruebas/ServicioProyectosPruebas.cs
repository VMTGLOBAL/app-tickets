namespace Viamatica.Tickets.Pruebas;

public class ServicioProyectosPruebas
{
    private readonly Escenario _escenario = new();
    private ServicioProyectos Servicio => _escenario.ServicioProyectos;
    private Actor Admin => _escenario.ActorAdmin;

    [Fact]
    public async Task Crear_guarda_el_proyecto_con_el_flujo_por_defecto()
    {
        var creado = await Servicio.CrearAsync(new CrearProyectoSolicitud("WEB", "Sitio web", null, "mcedeno"), Admin);

        Assert.Equal(("WEB", "Mateo Cedeño"), (creado.Clave, creado.Lider.Nombre));
        Assert.Equal(4, _escenario.Proyectos.Proyectos.Single(p => p.Clave == "WEB").Estados.Count);
        Assert.Equal(1, _escenario.Proyectos.Guardados);
    }

    [Fact]
    public async Task R1_la_clave_de_un_proyecto_no_se_repite()
    {
        var error = await Assert.ThrowsAsync<ErrorDominio>(
            () => Servicio.CrearAsync(new CrearProyectoSolicitud("ABC", "Otro", null, "mcedeno"), Admin));

        Assert.Equal("Ya existe un proyecto con la clave «ABC». Usa otra clave.", error.Message);
        Assert.Equal(0, _escenario.Proyectos.Guardados);
    }

    [Fact]
    public async Task Crear_con_un_lider_desconocido_no_se_encuentra()
    {
        var error = await Assert.ThrowsAsync<NoEncontrado>(
            () => Servicio.CrearAsync(new CrearProyectoSolicitud("WEB", "Sitio web", null, "nadie"), Admin));

        Assert.Equal("No existe el usuario «nadie».", error.Message);
    }

    [Fact]
    public async Task Listar_cuenta_los_tickets_por_categoria()
    {
        _escenario.NuevoTicket();
        _escenario.TicketEn("En curso");
        _escenario.TicketEn("En revisión");
        _escenario.TicketEn("Hecho");

        var proyecto = Assert.Single(await Servicio.ListarAsync());

        Assert.Equal(new ConteoCategorias(1, 2, 1), proyecto.Conteos);
    }

    [Fact]
    public async Task Archivar_marca_el_proyecto_y_lo_guarda()
    {
        var archivado = await Servicio.ArchivarAsync("abc", Admin);

        Assert.True(archivado.Archivado);
        Assert.Equal(1, _escenario.Proyectos.Guardados);
        Assert.True((await Servicio.ObtenerAsync("ABC")).Archivado);
    }

    [Fact]
    public async Task R26_un_miembro_no_crea_ni_archiva_proyectos()
    {
        var miembro = _escenario.ActorPersona;

        var alCrear = await Assert.ThrowsAsync<NoAutorizado>(() => Servicio.CrearAsync(
            new CrearProyectoSolicitud("WEB", "Sitio web", null, "mcedeno"), miembro));
        var alArchivar = await Assert.ThrowsAsync<NoAutorizado>(() => Servicio.ArchivarAsync("ABC", miembro));

        Assert.Equal("Solo un administrador puede hacer esto.", alCrear.Message);
        Assert.Equal("Solo un administrador puede hacer esto.", alArchivar.Message);
        Assert.Equal(0, _escenario.Proyectos.Guardados);
    }

    [Fact]
    public async Task Un_proyecto_inexistente_no_se_encuentra()
    {
        var error = await Assert.ThrowsAsync<NoEncontrado>(() => Servicio.ObtenerAsync("ZZZ"));

        Assert.Equal("No existe el proyecto ZZZ.", error.Message);
    }
}
