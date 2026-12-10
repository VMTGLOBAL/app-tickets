namespace Viamatica.Tickets.Dominio.Puertos;

public record ConteoEstado(int EstadoId, int Total);

/// <summary>Lecturas de proyectos. Lo que devuelven no se modifica.</summary>
public interface IConsultaProyectos
{
    Task<IReadOnlyList<Proyecto>> ListarAsync();

    Task<Proyecto?> LeerPorClaveAsync(string clave);

    Task<Proyecto?> LeerPorIdAsync(int id);

    Task<IReadOnlyList<ConteoEstado>> ContarTicketsPorEstadoAsync();
}
