namespace Viamatica.Tickets.Pruebas;

public class TicketPruebas
{
    private const string Nota = "Se corrigió el cálculo del total.";
    private static readonly DateTime Despues = Escenario.Fecha.AddHours(1);

    private readonly Escenario _escenario = new();
    private Proyecto Proyecto => _escenario.Proyecto;
    private Actor Actor => _escenario.ActorPersona;

    private Ticket Crear(CrearTicketSolicitud datos, Usuario? informante = null) =>
        Ticket.Crear(Proyecto, datos, informante ?? _escenario.Lider, 1, Escenario.Fecha);

    private static CrearTicketSolicitud Datos(string titulo = "Título válido") => new("ABC", TipoTicket.Error, titulo);

    private void Mover(Ticket ticket, string destino, string? resolucion = null, string? commit = null, string? motivo = null) =>
        ticket.CambiarEstado(
            Proyecto, new TransicionSolicitud(destino, resolucion, commit, motivo), 7, Actor, Despues);

    // R7

    [Fact]
    public void R7_un_proyecto_archivado_no_admite_tickets_nuevos_ni_cambios()
    {
        var ticket = _escenario.NuevoTicket();
        Proyecto.Archivar();
        Action[] escrituras =
        [
            () => Crear(Datos()),
            () => ticket.CambiarTitulo(Proyecto, "Otro título", Actor, Despues),
            () => ticket.Asignar(Proyecto, _escenario.Persona, null, Actor, Despues),
            () => ticket.CambiarEtiquetas(Proyecto, ["api"], Actor, Despues),
            () => Mover(ticket, "En curso"),
            () => ticket.Comentar(Proyecto, "Un comentario", _escenario.Persona, "Sesión web", Despues),
        ];

        Assert.All(escrituras, escritura => Assert.Equal(
            "El proyecto ABC está archivado: solo se puede consultar.",
            Assert.Throws<ErrorDominio>(escritura).Message));
        Assert.Empty(ticket.Historial);
    }

    // R8

    [Fact]
    public void R8_un_ticket_nace_en_el_estado_inicial_sin_responsable_y_con_prioridad_Media()
    {
        var ticket = Crear(Datos());

        Assert.Equal(_escenario.IdEstado("Por hacer"), ticket.EstadoId);
        Assert.Null(ticket.ResponsableId);
        Assert.Equal(Prioridad.Media, ticket.Prioridad);
        Assert.Equal(("ABC-1", 1, Escenario.Fecha), (ticket.Clave, ticket.Numero, ticket.CreadoEl));
        Assert.Empty(ticket.Historial);
    }

    [Fact]
    public void R8_cada_ticket_toma_el_siguiente_numero_y_respeta_la_prioridad_pedida()
    {
        Crear(Datos());

        var segundo = Crear(Datos() with { Prioridad = Prioridad.Alta });

        Assert.Equal(("ABC-2", Prioridad.Alta), (segundo.Clave, segundo.Prioridad));
        Assert.Equal(3, Proyecto.SiguienteNumero);
    }

    [Fact]
    public void R8_un_ticket_rechazado_no_consume_numero()
    {
        Assert.Throws<ErrorDominio>(() => Crear(Datos("no")));

        Assert.Equal(1, Proyecto.SiguienteNumero);
    }

    // R9

    [Theory]
    [InlineData(5)]
    [InlineData(150)]
    public void R9_el_titulo_admite_de_5_a_150_caracteres_sin_contar_los_extremos(int largo)
    {
        var titulo = new string('a', largo);

        var ticket = Crear(Datos($"   {titulo}   "));

        Assert.Equal(titulo, ticket.Titulo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abcd")]
    [InlineData("      ab      ")]
    public void R9_un_titulo_corto_se_rechaza(string titulo)
    {
        var error = Assert.Throws<ErrorDominio>(() => Crear(Datos(titulo)));

        Assert.Equal("El título debe tener de 5 a 150 caracteres.", error.Message);
    }

    [Fact]
    public void R9_un_titulo_de_151_caracteres_se_rechaza()
    {
        var ticket = _escenario.NuevoTicket();

        var error = Assert.Throws<ErrorDominio>(
            () => ticket.CambiarTitulo(Proyecto, new string('a', 151), Actor, Despues));

        Assert.Equal("El título debe tener de 5 a 150 caracteres.", error.Message);
    }

    [Fact]
    public void La_descripcion_admite_hasta_8000_caracteres()
    {
        var error = Assert.Throws<ErrorDominio>(
            () => Crear(Datos() with { Descripcion = new string('a', 8001) }));

        Assert.Equal("La descripción admite hasta 8.000 caracteres.", error.Message);
    }

    // R10

    [Fact]
    public void R10_un_administrador_puede_ser_responsable()
    {
        var ticket = _escenario.NuevoTicket();

        ticket.Asignar(Proyecto, _escenario.Administrador, null, Actor, Despues);

        Assert.Equal(_escenario.Administrador.Id, ticket.ResponsableId);
    }

    [Fact]
    public void R10_el_responsable_debe_estar_activo()
    {
        var ticket = _escenario.NuevoTicket();

        var error = Assert.Throws<ErrorDominio>(
            () => ticket.Asignar(Proyecto, _escenario.Inactivo, null, Actor, Despues));

        Assert.Equal("El responsable debe ser un usuario activo: «exsocio» está inactivo.", error.Message);
        Assert.Null(ticket.ResponsableId);
    }

    [Fact]
    public void R10_el_informante_debe_estar_activo()
    {
        var error = Assert.Throws<ErrorDominio>(() => Crear(Datos(), _escenario.Inactivo));

        Assert.Equal("El informante debe ser un usuario activo: «exsocio» está inactivo.", error.Message);
    }

    // R11

    [Fact]
    public void R11_un_ticket_cambia_de_estado_por_una_transicion_del_flujo()
    {
        var ticket = _escenario.NuevoTicket();

        Mover(ticket, "En curso");

        Assert.Equal(_escenario.IdEstado("En curso"), ticket.EstadoId);
    }

    [Fact]
    public void R11_sin_transicion_el_ticket_no_cambia_y_se_dicen_las_opciones()
    {
        var ticket = _escenario.NuevoTicket();

        var error = Assert.Throws<ErrorDominio>(() => Mover(ticket, "Hecho", Nota));

        Assert.Equal(
            "No hay una transición de «Por hacer» a «Hecho». Desde «Por hacer» puedes pasar a: En curso.",
            error.Message);
        Assert.Equal(_escenario.IdEstado("Por hacer"), ticket.EstadoId);
    }

    // R12

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("d55cf4e")]
    [InlineData("0123456789abcdef0123456789ABCDEF01234567")]
    public void R12_pasar_a_Hecho_con_nota_registra_la_resolucion(string? commit)
    {
        var ticket = _escenario.TicketEn("En curso");

        Mover(ticket, "Hecho", "0123456789", commit);

        Assert.Equal(("0123456789", commit ?? ""), (ticket.Resolucion, ticket.CommitSolucion));
        Assert.Equal(Despues, ticket.ResueltoEl);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("corta")]
    [InlineData("   123456789   ")]
    public void R12_pasar_a_Hecho_sin_nota_suficiente_se_rechaza(string? nota)
    {
        var ticket = _escenario.TicketEn("En curso");

        var error = Assert.Throws<ErrorDominio>(() => Mover(ticket, "Hecho", nota));

        Assert.Equal("Pasar a Hecho exige una nota de resolución de al menos 10 caracteres.", error.Message);
        Assert.Equal(_escenario.IdEstado("En curso"), ticket.EstadoId);
        Assert.Null(ticket.ResueltoEl);
    }

    [Theory]
    [InlineData("abc123")]
    [InlineData("g234567")]
    [InlineData("0123456789abcdef0123456789abcdef012345678")]
    public void R12_un_commit_que_no_es_un_hash_se_rechaza(string commit)
    {
        var ticket = _escenario.TicketEn("En curso");

        var error = Assert.Throws<ErrorDominio>(() => Mover(ticket, "Hecho", Nota, commit));

        Assert.Equal(
            "El commit debe tener de 7 a 40 caracteres hexadecimales (0-9, a-f), o déjalo vacío.",
            error.Message);
        Assert.Equal("", ticket.Resolucion);
    }

    // R13

    [Fact]
    public void R13_reabrir_con_motivo_lo_guarda_como_comentario_y_limpia_la_resolucion()
    {
        var ticket = _escenario.TicketEn("Hecho");

        Mover(ticket, "Por hacer", motivo: "El total sigue saliendo mal.");

        var comentario = Assert.Single(ticket.Comentarios);
        Assert.Equal(("El total sigue saliendo mal.", Actor.UsuarioId), (comentario.Texto, comentario.AutorId));
        Assert.Equal(("", "", (DateTime?)null), (ticket.Resolucion, ticket.CommitSolucion, ticket.ResueltoEl));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("porque sí")]
    public void R13_reabrir_sin_motivo_suficiente_se_rechaza(string? motivo)
    {
        var ticket = _escenario.TicketEn("Hecho");

        var error = Assert.Throws<ErrorDominio>(() => Mover(ticket, "Por hacer", motivo: motivo));

        Assert.Equal("Reabrir un ticket exige un motivo de al menos 10 caracteres.", error.Message);
        Assert.Equal(_escenario.IdEstado("Hecho"), ticket.EstadoId);
        Assert.NotEqual("", ticket.Resolucion);
    }

    [Fact]
    public void R12_y_R13_no_piden_nada_entre_dos_estados_Hecho()
    {
        var ticket = _escenario.TicketEn("Hecho");
        var resolucion = ticket.Resolucion;
        Proyecto.AgregarEstado("Publicado", CategoriaEstado.Hecho);
        Proyecto.AgregarTransicion("Publicar", "Hecho", "Publicado");
        _escenario.Proyectos.Agregar(Proyecto);

        Mover(ticket, "Publicado");

        Assert.Equal(resolucion, ticket.Resolucion);
        Assert.Empty(ticket.Comentarios);
    }

    // R14

    [Fact]
    public void R14_un_ticket_resuelto_no_admite_cambios_en_sus_datos()
    {
        var ticket = _escenario.TicketEn("Hecho");
        Action[] cambios =
        [
            () => ticket.CambiarTitulo(Proyecto, "Otro título", Actor, Despues),
            () => ticket.CambiarDescripcion(Proyecto, "Otra descripción", Actor, Despues),
            () => ticket.CambiarTipo(Proyecto, TipoTicket.Mejora, Actor, Despues),
            () => ticket.CambiarPrioridad(Proyecto, Prioridad.Baja, Actor, Despues),
            () => ticket.Asignar(Proyecto, _escenario.Persona, null, Actor, Despues),
            () => ticket.CambiarEtiquetas(Proyecto, ["api"], Actor, Despues),
        ];

        Assert.All(cambios, cambio => Assert.Equal(
            "El ticket ABC-1 está resuelto: reábrelo para cambiar sus datos. Sí puedes comentarlo.",
            Assert.Throws<ErrorDominio>(cambio).Message));
    }

    [Fact]
    public void R14_un_ticket_resuelto_si_admite_comentarios()
    {
        var ticket = _escenario.TicketEn("Hecho");

        ticket.Comentar(Proyecto, "Verificado en producción.", _escenario.Persona, "Sesión web", Despues);

        Assert.Single(ticket.Comentarios);
    }

    // R15

    [Fact]
    public void R15_admite_8_etiquetas_y_junta_las_repetidas()
    {
        var ticket = Crear(Datos() with { Etiquetas = ["a", "b", "c", "d", "e", "f", "g", "API", "api", " "] });

        Assert.Equal(["a", "b", "c", "d", "e", "f", "g", "api"], ticket.Etiquetas.Select(e => e.Nombre));
    }

    [Fact]
    public void R15_mas_de_8_etiquetas_se_rechaza()
    {
        var ticket = _escenario.NuevoTicket();
        string[] nueve = ["a", "b", "c", "d", "e", "f", "g", "h", "i"];

        var error = Assert.Throws<ErrorDominio>(() => ticket.CambiarEtiquetas(Proyecto, nueve, Actor, Despues));

        Assert.Equal("Un ticket admite como máximo 8 etiquetas.", error.Message);
        Assert.Empty(ticket.Etiquetas);
    }

    [Fact]
    public void Una_etiqueta_de_mas_de_30_caracteres_se_rechaza()
    {
        var larga = new string('a', 31);

        var error = Assert.Throws<ErrorDominio>(() => Crear(Datos() with { Etiquetas = [larga] }));

        Assert.Equal($"La etiqueta «{larga}» supera los 30 caracteres. Acórtala.", error.Message);
    }

    // R16

    [Theory]
    [InlineData(1)]
    [InlineData(4000)]
    public void R16_un_comentario_admite_de_1_a_4000_caracteres(int largo)
    {
        var ticket = _escenario.NuevoTicket();

        ticket.Comentar(Proyecto, new string('a', largo), _escenario.Persona, "Sesión web", Despues);

        Assert.Equal(largo, Assert.Single(ticket.Comentarios).Texto.Length);
        Assert.Equal(Despues, ticket.ActualizadoEl);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4001)]
    public void R16_un_comentario_vacio_o_demasiado_largo_se_rechaza(int largo)
    {
        var ticket = _escenario.NuevoTicket();

        var error = Assert.Throws<ErrorDominio>(
            () => ticket.Comentar(Proyecto, new string('a', largo), _escenario.Persona, "Sesión web", Despues));

        Assert.Equal("El comentario debe tener de 1 a 4.000 caracteres.", error.Message);
    }

    [Fact]
    public void R16_el_autor_del_comentario_debe_estar_activo()
    {
        var ticket = _escenario.NuevoTicket();

        var error = Assert.Throws<ErrorDominio>(
            () => ticket.Comentar(Proyecto, "Hola", _escenario.Inactivo, "Sesión web", Despues));

        Assert.Equal(
            "El autor del comentario debe ser un usuario activo: «exsocio» está inactivo.", error.Message);
    }

    // R17

    [Fact]
    public void R17_cada_cambio_queda_en_el_historial_con_el_texto_que_ve_una_persona()
    {
        var ticket = _escenario.NuevoTicket("Título original");

        ticket.CambiarTitulo(Proyecto, "Título nuevo", Actor, Despues);
        ticket.CambiarDescripcion(Proyecto, "Detalle", Actor, Despues);
        ticket.CambiarTipo(Proyecto, TipoTicket.Mejora, Actor, Despues);
        ticket.CambiarPrioridad(Proyecto, Prioridad.Critica, Actor, Despues);
        ticket.Asignar(Proyecto, _escenario.Persona, null, Actor, Despues);
        ticket.CambiarEtiquetas(Proyecto, ["web", "api"], Actor, Despues);
        Mover(ticket, "En curso");

        Assert.Equal(
            [
                ("Título", "Título original", "Título nuevo"),
                ("Descripción", "", "Detalle"),
                ("Tipo", "Tarea", "Mejora"),
                ("Prioridad", "Media", "Crítica"),
                ("Responsable", "Sin responsable", "Mateo Cedeño"),
                ("Etiquetas", "", "api, web"),
                ("Estado", "Por hacer", "En curso"),
            ],
            ticket.Historial.Select(c => (c.Campo, c.ValorAnterior, c.ValorNuevo)));
        Assert.All(ticket.Historial, c => Assert.Equal((Actor.UsuarioId, Despues), (c.AutorId, c.Fecha)));
        Assert.Equal(Despues, ticket.ActualizadoEl);
    }

    [Fact]
    public void R17_un_cambio_que_deja_el_mismo_valor_no_agrega_nada()
    {
        var ticket = _escenario.NuevoTicket("Título original");
        ticket.CambiarEtiquetas(Proyecto, ["api", "web"], Actor, Escenario.Fecha);
        ticket.Asignar(Proyecto, _escenario.Persona, null, Actor, Escenario.Fecha);
        var entradas = ticket.Historial.Count;

        ticket.CambiarTitulo(Proyecto, "  Título original ", Actor, Despues);
        ticket.CambiarDescripcion(Proyecto, "", Actor, Despues);
        ticket.CambiarTipo(Proyecto, TipoTicket.Tarea, Actor, Despues);
        ticket.CambiarPrioridad(Proyecto, Prioridad.Media, Actor, Despues);
        ticket.Asignar(Proyecto, _escenario.Persona, _escenario.Persona, Actor, Despues);
        ticket.CambiarEtiquetas(Proyecto, ["WEB", "Api"], Actor, Despues);

        Assert.Equal(entradas, ticket.Historial.Count);
        Assert.Equal(Escenario.Fecha, ticket.ActualizadoEl);
    }

    // R18 (la posición se calcula en ServicioTransicionesPruebas)

    [Fact]
    public void R18_al_cambiar_de_estado_toma_la_posicion_recibida()
    {
        var ticket = _escenario.NuevoTicket();

        Mover(ticket, "En curso");

        Assert.Equal(7, ticket.Orden);
    }

    // Importación desde las semillas

    private TicketImportado Importado(string estado = "Por hacer") => new(
        12, TipoTicket.Tarea, "Título válido", "", Prioridad.Alta, estado,
        _escenario.Lider, null, ["API"], 3, Escenario.Fecha, null, "", "");

    private TicketImportado Resuelto() => Importado("Hecho") with
    {
        ResueltoEl = Despues,
        Resolucion = Nota,
        Commit = "d55cf4e",
    };

    [Fact]
    public void Importar_respeta_el_numero_y_deja_el_siguiente()
    {
        var ticket = Ticket.Importar(Proyecto, Importado("En curso"));

        Assert.Equal(("ABC-12", _escenario.IdEstado("En curso"), 3), (ticket.Clave, ticket.EstadoId, ticket.Orden));
        Assert.Equal(["api"], ticket.Etiquetas.Select(e => e.Nombre));
        Assert.Equal(13, Proyecto.SiguienteNumero);
        Assert.Empty(ticket.Historial);
    }

    [Fact]
    public void R12_un_ticket_importado_en_Hecho_conserva_su_resolucion_y_su_fecha()
    {
        var ticket = Ticket.Importar(Proyecto, Resuelto());

        Assert.Equal((Nota, "d55cf4e"), (ticket.Resolucion, ticket.CommitSolucion));
        Assert.Equal((Despues, Despues), (ticket.ResueltoEl, ticket.ActualizadoEl));
    }

    [Fact]
    public void R12_un_ticket_importado_en_Hecho_sin_nota_se_rechaza()
    {
        var error = Assert.Throws<ErrorDominio>(
            () => Ticket.Importar(Proyecto, Resuelto() with { Resolucion = "" }));

        Assert.Equal("Pasar a Hecho exige una nota de resolución de al menos 10 caracteres.", error.Message);
    }

    [Fact]
    public void Importar_en_Hecho_sin_fecha_de_resolucion_se_rechaza()
    {
        var error = Assert.Throws<ErrorDominio>(
            () => Ticket.Importar(Proyecto, Resuelto() with { ResueltoEl = null }));

        Assert.Equal("Un ticket en Hecho necesita su fecha de resolución.", error.Message);
    }

    [Fact]
    public void Importar_sin_resolver_no_admite_resolucion()
    {
        var error = Assert.Throws<ErrorDominio>(
            () => Ticket.Importar(Proyecto, Importado() with { Resolucion = Nota }));

        Assert.Equal("Solo un ticket en Hecho lleva resolución, commit o fecha de resolución.", error.Message);
    }

    [Fact]
    public void Importar_exige_un_estado_del_proyecto()
    {
        var error = Assert.Throws<NoEncontrado>(() => Ticket.Importar(Proyecto, Importado("Perdido")));

        Assert.Equal("No existe el estado «Perdido» en el proyecto ABC.", error.Message);
    }
}
