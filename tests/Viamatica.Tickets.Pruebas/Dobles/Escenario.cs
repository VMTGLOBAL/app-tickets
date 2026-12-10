namespace Viamatica.Tickets.Pruebas.Dobles;

/// <summary>Un proyecto «ABC» con el flujo por defecto, cuatro usuarios y los servicios conectados.</summary>
public class Escenario
{
    public static readonly DateTime Fecha = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>La clave de los usuarios de prueba; el protector falso la guarda sin cifrar.</summary>
    public const string ClaveDePrueba = "clave-de-prueba";

    public Usuario Lider { get; } = NuevoUsuario(1, "lparedes", "Lucía Paredes");
    public Usuario Persona { get; } = NuevoUsuario(2, "mcedeno", "Mateo Cedeño");
    public Usuario Administrador { get; } = NuevoUsuario(3, "admin", "Administración", esAdministrador: true);
    public Usuario Inactivo { get; } = NuevoUsuario(4, "exsocio", "Persona Inactiva", activo: false);

    public RepositorioUsuariosEnMemoria Usuarios { get; } = new();
    public RepositorioTicketsEnMemoria Tickets { get; } = new();
    public RepositorioTokensEnMemoria Tokens { get; } = new();
    public ProtectorClavesFalso Protector { get; } = new();
    public GeneradorTokensFalso Generador { get; } = new();
    public RepositorioProyectosEnMemoria Proyectos { get; }
    public Proyecto Proyecto { get; }

    public Escenario()
    {
        Usuarios.Usuarios.AddRange([Lider, Persona, Administrador, Inactivo]);
        Usuarios.Usuarios.ForEach(u => u.AsignarClave(Protector.Proteger(ClaveDePrueba)));
        Proyectos = new RepositorioProyectosEnMemoria(Tickets);
        Proyecto = Proyectos.Agregar(Proyecto.Crear("ABC", "Proyecto de prueba", "", Lider));
    }

    public Actor ActorPersona => ActorDe(Persona);
    public Actor ActorAdmin => ActorDe(Administrador);

    public ServicioAcceso ServicioAcceso => new(Usuarios, Tokens, Protector, Generador);
    public ServicioTokens ServicioTokens => new(Tokens, Generador);
    public ServicioUsuarios ServicioUsuarios => new(Usuarios, Tokens, Protector);
    public ServicioProyectos ServicioProyectos => new(Proyectos, Proyectos, Usuarios);
    public ServicioFlujo ServicioFlujo => new(Proyectos, Proyectos);
    public ServicioTickets ServicioTickets => new(Tickets, Tickets, Proyectos, Proyectos, Usuarios);
    public ServicioTransiciones ServicioTransiciones => new(Tickets, Tickets, Proyectos, Usuarios);
    public ServicioComentarios ServicioComentarios => new(Tickets, Proyectos, Usuarios);
    public ServicioTablero ServicioTablero => new(Tickets, Proyectos, Usuarios);

    public int IdEstado(string nombre) => Proyecto.EstadoPorNombre(nombre).Id;

    public Ticket NuevoTicket(string titulo = "Corregir el total del carrito")
    {
        var orden = Tickets.Tickets.Count + 1;
        var datos = new CrearTicketSolicitud("ABC", TipoTicket.Tarea, titulo);
        return Tickets.Agregar(Ticket.Crear(Proyecto, datos, Lider, orden, Fecha));
    }

    /// <summary>Un ticket llevado hasta el estado pedido por las transiciones del flujo.</summary>
    public Ticket TicketEn(string estado)
    {
        var ticket = NuevoTicket();
        if (estado == "Por hacer") return ticket;

        Mover(ticket, "En curso");
        if (estado != "En curso") Mover(ticket, estado, "Se corrigió el cálculo del total.");
        return ticket;
    }

    public void Mover(Ticket ticket, string destino, string? resolucion = null, string? motivo = null) =>
        ticket.CambiarEstado(
            Proyecto, new TransicionSolicitud(destino, resolucion, null, motivo), 1, ActorPersona, Fecha);

    /// <summary>Como lo armaría una sesión web de ese usuario.</summary>
    public static Actor ActorDe(Usuario u, string via = TokenAcceso.NombreSesion) =>
        new(u.Id, u.Alias, u.Nombre, u.EsAdministrador, via, 0, TipoToken.Sesion);

    private static Usuario NuevoUsuario(
        int id, string alias, string nombre, bool esAdministrador = false, bool activo = true) =>
        new() { Id = id, Alias = alias, Nombre = nombre, EsAdministrador = esAdministrador, Activo = activo };
}
