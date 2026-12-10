namespace Viamatica.Tickets.Dominio.Puertos;

public interface IRepositorioTickets
{
    /// <summary>El ticket con todo su detalle, listo para modificarlo y guardarlo.</summary>
    Task<Ticket?> BuscarParaEditarAsync(string clave);

    /// <summary>
    /// Guarda de una sola vez el ticket nuevo y el número que consumió del proyecto.
    /// Si otro tomó ese número, no guarda nada y lanza <see cref="ConflictoDeNumero"/>.
    /// </summary>
    Task AgregarAsync(Proyecto proyecto, Ticket ticket);

    Task GuardarAsync(Ticket ticket);

    /// <summary>La posición al final de la columna de ese estado.</summary>
    Task<int> SiguienteOrdenAsync(int estadoId);
}
