namespace Viamatica.Tickets.Pruebas;

public class ProyectoPruebas
{
    private const string ClaveInvalida =
        "La clave del proyecto debe tener de 2 a 10 letras mayúsculas (A-Z), sin números ni espacios.";

    private readonly Escenario _escenario = new();
    private Proyecto Proyecto => _escenario.Proyecto;

    // R1

    [Theory]
    [InlineData("AB")]
    [InlineData("ABCDEFGHIJ")]
    public void R1_una_clave_de_2_a_10_letras_mayusculas_es_valida(string clave)
    {
        var proyecto = Proyecto.Crear(clave, "Nombre", "", _escenario.Lider);

        Assert.Equal(clave, proyecto.Clave);
    }

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("ABCDEFGHIJK")]
    [InlineData("ab")]
    [InlineData("A1")]
    [InlineData("A B")]
    [InlineData("AÑ")]
    [InlineData("AB\n")]
    public void R1_otra_clave_se_rechaza(string clave)
    {
        var error = Assert.Throws<ErrorDominio>(() => Proyecto.Crear(clave, "Nombre", "", _escenario.Lider));

        Assert.Equal(ClaveInvalida, error.Message);
    }

    [Fact]
    public void El_lider_debe_ser_un_usuario_activo()
    {
        var error = Assert.Throws<ErrorDominio>(
            () => Proyecto.Crear("XY", "Nombre", "", _escenario.Inactivo));

        Assert.Equal("El líder del proyecto debe ser un usuario activo: «exsocio» está inactivo.", error.Message);
    }

    [Fact]
    public void El_nombre_del_proyecto_es_obligatorio()
    {
        var error = Assert.Throws<ErrorDominio>(() => Proyecto.Crear("XY", "   ", "", _escenario.Lider));

        Assert.Equal("El nombre del proyecto debe tener de 1 a 100 caracteres.", error.Message);
    }

    // R2

    [Fact]
    public void R2_un_proyecto_nuevo_nace_con_los_estados_por_defecto()
    {
        var estados = Proyecto.Crear("XY", "Nombre", "", _escenario.Lider).Estados;

        Assert.Equal(
            [
                ("Por hacer", CategoriaEstado.PorHacer, 1, true),
                ("En curso", CategoriaEstado.EnCurso, 2, false),
                ("En revisión", CategoriaEstado.EnCurso, 3, false),
                ("Hecho", CategoriaEstado.Hecho, 4, false),
            ],
            estados.Select(e => (e.Nombre, e.Categoria, e.Orden, e.EsInicial)));
    }

    [Fact]
    public void R2_un_proyecto_nuevo_nace_con_las_transiciones_por_defecto()
    {
        var transiciones = Proyecto.Crear("XY", "Nombre", "", _escenario.Lider).Transiciones;

        Assert.Equal(
            [
                ("Iniciar", "Por hacer", "En curso"),
                ("Detener", "En curso", "Por hacer"),
                ("Enviar a revisión", "En curso", "En revisión"),
                ("Devolver", "En revisión", "En curso"),
                ("Aprobar", "En revisión", "Hecho"),
                ("Resolver", "En curso", "Hecho"),
                ("Reabrir", "Hecho", "Por hacer"),
            ],
            transiciones.Select(t => (t.Nombre, t.EstadoOrigen!.Nombre, t.EstadoDestino!.Nombre)));
    }

    // R3

    [Fact]
    public void R3_el_flujo_por_defecto_es_valido()
    {
        Assert.Null(Record.Exception(Proyecto.ValidarFlujo));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R3_exige_exactamente_un_estado_inicial(bool todosIniciales)
    {
        Proyecto.Estados.ForEach(e => e.EsInicial = todosIniciales);

        var error = Assert.Throws<ErrorDominio>(Proyecto.ValidarFlujo);

        Assert.Equal("El flujo debe tener exactamente un estado inicial.", error.Message);
    }

    [Fact]
    public void R3_el_estado_inicial_es_de_categoria_Por_hacer()
    {
        var id = _escenario.IdEstado("Por hacer");

        var error = Assert.Throws<ErrorDominio>(
            () => Proyecto.ActualizarEstado(id, "Por hacer", CategoriaEstado.EnCurso, 1, false));

        Assert.Equal("El estado inicial debe ser de categoría Por hacer.", error.Message);
    }

    [Fact]
    public void R3_no_se_puede_quitar_la_categoria_al_unico_estado_Hecho()
    {
        var id = _escenario.IdEstado("Hecho");

        var error = Assert.Throws<ErrorDominio>(
            () => Proyecto.ActualizarEstado(id, "Hecho", CategoriaEstado.EnCurso, 4, false));

        Assert.Equal(
            "El flujo debe tener al menos un estado de categoría Hecho. Agrega otro antes de cambiar este.",
            error.Message);
    }

    [Fact]
    public void R3_un_flujo_sin_estado_Hecho_no_es_valido()
    {
        Proyecto.Estados.RemoveAll(e => e.Categoria == CategoriaEstado.Hecho);

        var error = Assert.Throws<ErrorDominio>(Proyecto.ValidarFlujo);

        Assert.Equal("El flujo debe tener al menos un estado de categoría Hecho.", error.Message);
    }

    // R4

    [Fact]
    public void R4_se_agrega_un_estado_con_nombre_nuevo_al_final()
    {
        var estado = Proyecto.AgregarEstado(" Bloqueado ", CategoriaEstado.EnCurso);

        Assert.Equal(("Bloqueado", 5), (estado.Nombre, estado.Orden));
    }

    [Theory]
    [InlineData("En curso")]
    [InlineData("  en CURSO ")]
    public void R4_no_se_repite_el_nombre_de_un_estado(string nombre)
    {
        var error = Assert.Throws<ErrorDominio>(() => Proyecto.AgregarEstado(nombre, CategoriaEstado.EnCurso));

        Assert.Equal($"Ya existe un estado «{nombre.Trim()}» en el proyecto. Usa otro nombre.", error.Message);
    }

    [Fact]
    public void R4_no_se_renombra_un_estado_con_el_nombre_de_otro()
    {
        var id = _escenario.IdEstado("En revisión");

        var error = Assert.Throws<ErrorDominio>(
            () => Proyecto.ActualizarEstado(id, "Hecho", CategoriaEstado.EnCurso, 3, false));

        Assert.Equal("Ya existe un estado «Hecho» en el proyecto. Usa otro nombre.", error.Message);
    }

    [Fact]
    public void Actualizar_un_estado_permite_renombrarlo_y_reordenarlo()
    {
        var id = _escenario.IdEstado("En revisión");

        Proyecto.ActualizarEstado(id, "Pruebas", CategoriaEstado.EnCurso, 2, false);

        Assert.Equal(
            ["Por hacer", "Pruebas", "En curso", "Hecho"],
            Proyecto.Estados.OrderBy(e => e.Orden).Select(e => e.Nombre));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void El_orden_de_un_estado_debe_caber_en_el_flujo(int orden)
    {
        var id = _escenario.IdEstado("En curso");

        var error = Assert.Throws<ErrorDominio>(
            () => Proyecto.ActualizarEstado(id, "En curso", CategoriaEstado.EnCurso, orden, false));

        Assert.Equal("El orden debe estar entre 1 y 4.", error.Message);
    }

    // R5

    [Fact]
    public void R5_eliminar_un_estado_elimina_sus_transiciones()
    {
        Proyecto.EliminarEstado(_escenario.IdEstado("En revisión"), tieneTickets: false);

        Assert.Equal(["Por hacer", "En curso", "Hecho"], Proyecto.Estados.Select(e => e.Nombre));
        Assert.Equal([1, 2, 3], Proyecto.Estados.Select(e => e.Orden));
        Assert.Equal(["Iniciar", "Detener", "Resolver", "Reabrir"], Proyecto.Transiciones.Select(t => t.Nombre));
    }

    [Theory]
    [InlineData("En curso", true, "No se puede eliminar «En curso» porque tiene tickets. Muévelos a otro estado primero.")]
    [InlineData("Por hacer", false, "No se puede eliminar «Por hacer» porque es el estado inicial.")]
    [InlineData("Hecho", false, "No se puede eliminar «Hecho» porque es el único estado de categoría Hecho. Agrega otro antes.")]
    public void R5_hay_estados_que_no_se_eliminan(string nombre, bool tieneTickets, string mensaje)
    {
        var id = _escenario.IdEstado(nombre);

        var error = Assert.Throws<ErrorDominio>(() => Proyecto.EliminarEstado(id, tieneTickets));

        Assert.Equal(mensaje, error.Message);
        Assert.Equal(4, Proyecto.Estados.Count);
    }

    [Fact]
    public void R5_no_cambia_la_categoria_de_un_estado_con_tickets()
    {
        var id = _escenario.IdEstado("En curso");

        var error = Assert.Throws<ErrorDominio>(
            () => Proyecto.ActualizarEstado(id, "En curso", CategoriaEstado.Hecho, 2, tieneTickets: true));

        Assert.Equal(
            "No se puede cambiar la categoría de «En curso» porque tiene tickets. Muévelos a otro estado primero.",
            error.Message);
    }

    // R6

    [Fact]
    public void R6_una_transicion_une_dos_estados_distintos()
    {
        var transicion = Proyecto.AgregarTransicion("Descartar", "Por hacer", "Hecho");

        Assert.Equal(
            (_escenario.IdEstado("Por hacer"), _escenario.IdEstado("Hecho")),
            (transicion.EstadoOrigenId, transicion.EstadoDestinoId));
    }

    [Theory]
    [InlineData("En curso", "En curso", "Una transición debe unir dos estados distintos.")]
    [InlineData("Por hacer", "En curso", "Ya existe una transición de «Por hacer» a «En curso».")]
    public void R6_se_rechaza_una_transicion_invalida(string origen, string destino, string mensaje)
    {
        var error = Assert.Throws<ErrorDominio>(() => Proyecto.AgregarTransicion("Otra", origen, destino));

        Assert.Equal(mensaje, error.Message);
    }

    [Fact]
    public void R6_los_estados_deben_ser_del_proyecto()
    {
        var error = Assert.Throws<NoEncontrado>(
            () => Proyecto.AgregarTransicion("Otra", "Por hacer", "Archivado"));

        Assert.Equal("No existe el estado «Archivado» en el proyecto ABC.", error.Message);
    }

    // R7 (el efecto sobre los tickets está en TicketPruebas)

    [Fact]
    public void R7_un_proyecto_activo_admite_cambios_en_su_flujo()
    {
        Assert.Null(Record.Exception(Proyecto.AsegurarActivo));
    }

    [Fact]
    public void R7_un_proyecto_archivado_no_admite_cambios_en_su_flujo()
    {
        Proyecto.Archivar();
        Action[] cambios =
        [
            () => Proyecto.AgregarEstado("Nuevo", CategoriaEstado.EnCurso),
            () => Proyecto.ActualizarEstado(_escenario.IdEstado("En curso"), "Otro", CategoriaEstado.EnCurso, 2, false),
            () => Proyecto.EliminarEstado(_escenario.IdEstado("En revisión"), false),
            () => Proyecto.AgregarTransicion("Otra", "Por hacer", "Hecho"),
            () => Proyecto.EliminarTransicion(Proyecto.Transiciones[0].Id),
        ];

        Assert.All(cambios, cambio => Assert.Equal(
            "El proyecto ABC está archivado: solo se puede consultar.",
            Assert.Throws<ErrorDominio>(cambio).Message));
    }
}
