namespace Viamatica.Tickets.Pruebas;

public class ServicioTicketsPruebas
{
    private readonly Escenario _escenario = new();
    private ServicioTickets Servicio => _escenario.ServicioTickets;
    private Actor Actor => _escenario.ActorPersona;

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

        await Servicio.AsignarAsync(clave, new AsignarSolicitud("admin"), Actor, Escenario.Fecha);
        var detalle = await Servicio.AsignarAsync(
            clave, new AsignarSolicitud(null), Actor, Escenario.Fecha.AddMinutes(1));

        Assert.Null(detalle.Responsable);
        Assert.Equal(
            ("Administración", "Sin responsable"),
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
        _escenario.TicketEn("En curso").ResponsableId = _escenario.Persona.Id;
        _escenario.TicketEn("Hecho");

        var pagina = await Servicio.ConsultarAsync(new FiltroTickets(
            Proyecto: "ABC", Estado: estado, Categoria: categoria, Responsable: responsable, Texto: texto), Actor);

        Assert.Equal(esperada, Assert.Single(pagina.Elementos).Clave);
    }

    [Fact]
    public async Task Consultar_ninguno_trae_los_tickets_sin_responsable_y_por_etiqueta()
    {
        _escenario.NuevoTicket().ResponsableId = _escenario.Persona.Id;
        var libre = _escenario.NuevoTicket();
        libre.CambiarEtiquetas(_escenario.Proyecto, ["base de datos"], Actor, Escenario.Fecha);

        var pagina = await Servicio.ConsultarAsync(
            new FiltroTickets(Responsable: "ninguno", Etiqueta: "Base de Datos"), Actor);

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

        var resultado = await Servicio.ConsultarAsync(new FiltroTickets(Pagina: pagina, Tamano: tamano), Actor);

        Assert.Equal(
            (paginaEsperada, tamanoEsperado, 25),
            (resultado.Pagina, resultado.Tamano, resultado.Total));
    }

    [Fact]
    public async Task Filtrar_por_un_estado_que_no_existe_no_se_encuentra()
    {
        var error = await Assert.ThrowsAsync<NoEncontrado>(
            () => Servicio.ConsultarAsync(new FiltroTickets(Estado: "Perdido"), Actor));

        Assert.Equal("No existe el estado «Perdido».", error.Message);
    }

    [Fact]
    public async Task Un_ticket_inexistente_no_se_encuentra()
    {
        var error = await Assert.ThrowsAsync<NoEncontrado>(() => Servicio.ObtenerAsync("ABC-99"));

        Assert.Equal("No existe el ticket ABC-99.", error.Message);
    }

    // R27

    [Fact]
    public async Task R27_mis_tickets_trae_los_mios_sin_resolver_por_prioridad_y_antiguedad()
    {
        Ticket Mio(Prioridad prioridad, int minutos, string estado = "Por hacer")
        {
            var ticket = _escenario.TicketEn(estado);
            (ticket.ResponsableId, ticket.Prioridad) = (Actor.UsuarioId, prioridad);
            ticket.CreadoEl = Escenario.Fecha.AddMinutes(minutos);
            return ticket;
        }

        var media = Mio(Prioridad.Media, 1);
        var altaNueva = Mio(Prioridad.Alta, 3);
        var altaAntigua = Mio(Prioridad.Alta, 2, "En curso");
        var critica = Mio(Prioridad.Critica, 4);
        var baja = Mio(Prioridad.Baja, 0, "En revisión");

        var mios = await Servicio.MisTicketsAsync(Actor);

        Assert.Equal(
            [critica.Clave, altaAntigua.Clave, altaNueva.Clave, media.Clave, baja.Clave],
            mios.Select(t => t.Clave));
    }

    [Fact]
    public async Task R27_mis_tickets_no_trae_los_resueltos_ni_los_de_otros()
    {
        _escenario.TicketEn("Hecho").ResponsableId = Actor.UsuarioId;
        _escenario.NuevoTicket().ResponsableId = _escenario.Lider.Id;
        _escenario.NuevoTicket();

        Assert.Empty(await Servicio.MisTicketsAsync(Actor));
    }

    // «yo»

    [Fact]
    public async Task Crear_con_yo_asigna_el_ticket_a_quien_lo_crea_sin_historial()
    {
        var detalle = await Servicio.CrearAsync(
            new CrearTicketSolicitud("ABC", TipoTicket.Error, "El total sale mal", Responsable: "yo"),
            Actor,
            Escenario.Fecha);

        Assert.Equal("mcedeno", detalle.Responsable?.Alias);
        Assert.Empty(detalle.Historial);
    }

    [Fact]
    public async Task Crear_con_un_responsable_inactivo_no_consume_numero()
    {
        var error = await Assert.ThrowsAsync<ErrorDominio>(() => Servicio.CrearAsync(
            new CrearTicketSolicitud("ABC", TipoTicket.Error, "El total sale mal", Responsable: "exsocio"),
            Actor,
            Escenario.Fecha));

        Assert.Equal("El responsable debe ser un usuario activo: «exsocio» está inactivo.", error.Message);
        Assert.Equal(1, _escenario.Proyecto.SiguienteNumero);
    }

    [Fact]
    public async Task Asignar_y_filtrar_con_yo_usan_el_alias_de_quien_actua()
    {
        var clave = _escenario.NuevoTicket().Clave;

        var detalle = await Servicio.AsignarAsync(clave, new AsignarSolicitud("YO"), Actor, Escenario.Fecha);
        var pagina = await Servicio.ConsultarAsync(new FiltroTickets(Responsable: "yo"), Actor);

        Assert.Equal("mcedeno", detalle.Responsable?.Alias);
        Assert.Equal(clave, Assert.Single(pagina.Elementos).Clave);
    }
}
