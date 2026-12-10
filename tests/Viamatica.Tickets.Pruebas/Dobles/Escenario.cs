namespace Viamatica.Tickets.Pruebas.Dobles;

/// <summary>Un proyecto «ABC» con el flujo por defecto, cuatro usuarios y los servicios conectados.</summary>
public class Escenario
{
    public static readonly DateTime Fecha = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    public Usuario Lider { get; } = NuevoUsuario(1, "lparedes", "Lucía Paredes");
    public Usuario Persona { get; } = NuevoUsuario(2, "mcedeno", "Mateo Cedeño");
    public Usuario Integracion { get; } = NuevoUsuario(3, "claude", "Claude (integración)", TipoUsuario.Integracion);
    public Usuario Inactivo { get; } = NuevoUsuario(4, "exsocio", "Persona Inactiva", activo: false);

    public RepositorioUsuariosEnMemoria Usuarios { get; } = new();
    public RepositorioTicketsEnMemoria Tickets { get; } = new();
    public RepositorioProyectosEnMemoria Proyectos { get; }
    public Proyecto Proyecto { get; }

    public Escenario()
    {
        Usuarios.Usuarios.AddRange([Lider, Persona, Integracion, Inactivo]);
        Proyectos = new RepositorioProyectosEnMemoria(Tickets);
        Proyecto = Proyectos.Agregar(Proyecto.Crear("ABC", "Proyecto de prueba", "", Lider));
    }

    public ServicioUsuarios ServicioUsuarios => new(Usuarios);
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
            Proyecto, new TransicionSolicitud(destino, resolucion, null, motivo), 1, Persona.Id, Fecha);

    private static Usuario NuevoUsuario(
        int id, string alias, string nombre, TipoUsuario tipo = TipoUsuario.Persona, bool activo = true) =>
        new() { Id = id, Alias = alias, Nombre = nombre, Tipo = tipo, Activo = activo };
}
