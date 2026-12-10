namespace Viamatica.Tickets.Pruebas;

public class ServicioTicketsPruebas
{
    private readonly Escenario _escenario = new();
    private ServicioTickets Servicio => _escenario.ServicioTickets;
    private int Actor => _escenario.Persona.Id;

    [Fact]
    public async Task Crear_devuelve_el_detalle_y_guarda_una_sola_vez()
    {
        var detalle = await Servicio.CrearAsync(
            new CrearTicketSolicitud("abc", TipoTicket.Error, "El total sale mal", Etiquetas: ["Web"]),
            Actor,
            Escenario.Fecha);

        Assert.Equal(("ABC-1", "Por hacer", "mcedeno"), (detalle.Clave, detalle.Estado, detalle.Informante.Alias));
        Assert.Equal(["web"], detalle.Etiquetas);
        Assert.Equal("Iniciar", Assert.Single(detalle.TransicionesDisponibles).Nombre);
        Assert.Equal(1, _escenario.Tickets.Guardados);
    }

    [Fact]
    public async Task Crear_reintenta_si_otro_tomo_el_numero()
    {
        _escenario.Tickets.ConflictosPendientes = 2;

        var detalle = await Servicio.CrearAsync(
            new CrearTicketSolicitud("ABC", TipoTicket.Error, "El total sale mal"), Actor, Escenario.Fecha);

        Assert.Equal(detalle.Clave, Assert.Single(_escenario.Tickets.Tickets).Clave);
        Assert.Equal(1, _escenario.Tickets.Guardados);
    }

    [Fact]
    public async Task Crear_se_rinde_con_un_mensaje_claro_si_el_conflicto_no_cede()
    {
        _escenario.Tickets.ConflictosPendientes = int.MaxValue;

        var error = await Assert.ThrowsAsync<ErrorDominio>(() => Servicio.CrearAsync(
            new CrearTicketSolicitud("ABC", TipoTicket.Error, "El total sale mal"), Actor, Escenario.Fecha));

        Assert.Equal(
            "Hay muchos tickets creándose a la vez en este proyecto. Vuelve a intentarlo.", error.Message);
        Assert.Empty(_escenario.Tickets.Tickets);
    }

    [Fact]
    public async Task Editar_cambia_solo_los_campos_que_llegan()
    {
        var ticket = _escenario.NuevoTicket("Título original");

        var detalle = await Servicio.EditarAsync(
            ticket.Clave, new EditarTicketSolicitud(Prioridad: Prioridad.Alta), Actor, Escenario.Fecha);

        Assert.Equal(("Título original", Prioridad.Alta), (detalle.Titulo, detalle.Prioridad));
        Assert.Equal("Prioridad", Assert.Single(detalle.Historial).Campo);
        Assert.Equal(1, _escenario.Tickets.Guardados);
    }

    [Fact]
    public async Task Asignar_y_quitar_al_responsable_queda_en_el_historial()
    {
        var clave = _escenario.NuevoTicket().Clave;

        await Servicio.AsignarAsync(clave, new AsignarSolicitud("claude"), Actor, Escenario.Fecha);
        var detalle = await Servicio.AsignarAsync(
            clave, new AsignarSolicitud(null), Actor, Escenario.Fecha.AddMinutes(1));

        Assert.Null(detalle.Responsable);
        Assert.Equal(
            ("Claude (integración)", "Sin responsable"),
            (detalle.Historial[0].ValorAnterior, detalle.Historial[0].ValorNuevo));
    }

    [Fact]
    public async Task El_historial_va_del_cambio_mas_reciente_al_mas_antiguo()
    {
        var ticket = _escenario.NuevoTicket();
        ticket.CambiarPrioridad(_escenario.Proyecto, Prioridad.Alta, Actor, Escenario.Fecha);
        ticket.CambiarTipo(_escenario.Proyecto, TipoTicket.Mejora, Actor, Escenario.Fecha.AddHours(1));

        var historial = await Servicio.HistorialAsync(ticket.Clave);

        Assert.Equal(["Tipo", "Prioridad"], historial.Select(c => c.Campo));
    }

    [Theory]
    [InlineData("En curso", null, null, null, "ABC-2")]
    [InlineData(null, CategoriaEstado.Hecho, null, null, "ABC-3")]
    [InlineData(null, null, "mcedeno", null, "ABC-2")]
    [InlineData(null, null, null, "falla", "ABC-1")]
    [InlineData(null, null, null, "abc-3", "ABC-3")]
    public async Task Consultar_filtra_por_estado_categoria_responsable_y_texto(
        string? estado, CategoriaEstado? categoria, string? responsable, string? texto, string esperada)
    {
        _escenario.NuevoTicket("Falla el carrito");
        _escenario.TicketEn("En curso").ResponsableId = Actor;
        _escenario.TicketEn("Hecho");

        var pagina = await Servicio.ConsultarAsync(new FiltroTickets(
            Proyecto: "ABC", Estado: estado, Categoria: categoria, Responsable: responsable, Texto: texto));

        Assert.Equal(esperada, Assert.Single(pagina.Elementos).Clave);
    }

    [Fact]
    public async Task Consultar_ninguno_trae_los_tickets_sin_responsable_y_por_etiqueta()
    {
        _escenario.NuevoTicket().ResponsableId = Actor;
        var libre = _escenario.NuevoTicket();
        libre.CambiarEtiquetas(_escenario.Proyecto, ["base de datos"], Actor, Escenario.Fecha);

        var pagina = await Servicio.ConsultarAsync(
            new FiltroTickets(Responsable: "ninguno", Etiqueta: "Base de Datos"));

        Assert.Equal(libre.Clave, Assert.Single(pagina.Elementos).Clave);
    }

    [Theory]
    [InlineData(null, null, 1, 20)]
    [InlineData(0, 0, 1, 20)]
    [InlineData(2, 500, 2, 100)]
    public async Task La_paginacion_usa_20_por_defecto_y_100_como_maximo(
        int? pagina, int? tamano, int paginaEsperada, int tamanoEsperado)
    {
        for (var i = 0; i < 25; i++) _escenario.NuevoTicket();

        var resultado = await Servicio.ConsultarAsync(new FiltroTickets(Pagina: pagina, Tamano: tamano));

        Assert.Equal(
            (paginaEsperada, tamanoEsperado, 25),
            (resultado.Pagina, resultado.Tamano, resultado.Total));
    }

    [Fact]
    public async Task Filtrar_por_un_estado_que_no_existe_no_se_encuentra()
    {
        var error = await Assert.ThrowsAsync<NoEncontrado>(
            () => Servicio.ConsultarAsync(new FiltroTickets(Estado: "Perdido")));

        Assert.Equal("No existe el estado «Perdido».", error.Message);
    }

    [Fact]
    public async Task Un_ticket_inexistente_no_se_encuentra()
    {
        var error = await Assert.ThrowsAsync<NoEncontrado>(() => Servicio.ObtenerAsync("ABC-99"));

        Assert.Equal("No existe el ticket ABC-99.", error.Message);
    }
}
