namespace Viamatica.Tickets.Dominio.Servicios;

/// <summary>Búsquedas que convierten «no está» en <see cref="NoEncontrado"/>.</summary>
internal static class Busquedas
{
    public static async Task<Proyecto> ProyectoAsync(this IConsultaProyectos proyectos, string clave) =>
        await proyectos.LeerPorClaveAsync(Claves.Normalizar(clave)) ?? throw SinProyecto(clave);

    public static async Task<Proyecto> ProyectoDeAsync(this IConsultaProyectos proyectos, Ticket ticket) =>
        await proyectos.LeerPorIdAsync(ticket.ProyectoId)
        ?? throw new NoEncontrado($"No existe el proyecto del ticket {ticket.Clave}.");

    public static async Task<Proyecto> ProyectoParaEditarAsync(this IRepositorioProyectos proyectos, string clave) =>
        await proyectos.BuscarParaEditarAsync(Claves.Normalizar(clave)) ?? throw SinProyecto(clave);

    public static async Task<Ticket> TicketAsync(this IConsultaTickets tickets, string clave, bool conDetalle) =>
        await tickets.LeerPorClaveAsync(Claves.Normalizar(clave), conDetalle) ?? throw SinTicket(clave);

    public static async Task<Ticket> TicketParaEditarAsync(this IRepositorioTickets tickets, string clave) =>
        await tickets.BuscarParaEditarAsync(Claves.Normalizar(clave)) ?? throw SinTicket(clave);

    public static async Task<Usuario> UsuarioAsync(this IRepositorioUsuarios usuarios, string alias) =>
        await usuarios.BuscarPorAliasAsync(alias.Trim().ToLowerInvariant())
        ?? throw new NoEncontrado($"No existe el usuario «{alias}».");

    public static async Task<Usuario> UsuarioParaEditarAsync(this IRepositorioUsuarios usuarios, string alias) =>
        await usuarios.BuscarParaEditarAsync(alias.Trim().ToLowerInvariant())
        ?? throw new NoEncontrado($"No existe el usuario «{alias}».");

    public static async Task<Usuario> UsuarioAsync(this IRepositorioUsuarios usuarios, int id) =>
        await usuarios.BuscarPorIdAsync(id) ?? throw new NoEncontrado("No existe ese usuario.");

    public static async Task<IReadOnlyDictionary<int, Usuario>> PorIdAsync(this IRepositorioUsuarios usuarios) =>
        (await usuarios.ListarAsync()).ToDictionary(u => u.Id);

    private static NoEncontrado SinProyecto(string clave) => new($"No existe el proyecto {clave}.");

    private static NoEncontrado SinTicket(string clave) => new($"No existe el ticket {clave}.");
}
