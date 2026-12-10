namespace Viamatica.Tickets.Dominio.Entidades;

public class Transicion
{
    public int Id { get; set; }
    public int ProyectoId { get; set; }
    public string Nombre { get; set; } = "";
    public int EstadoOrigenId { get; set; }
    public int EstadoDestinoId { get; set; }

    // Navegación: un estado recién agregado todavía no tiene Id.
    public Estado? EstadoOrigen { get; set; }
    public Estado? EstadoDestino { get; set; }

    public bool SaleDe(Estado estado) => Apunta(EstadoOrigen, EstadoOrigenId, estado);

    public bool LlegaA(Estado estado) => Apunta(EstadoDestino, EstadoDestinoId, estado);

    private static bool Apunta(Estado? referencia, int id, Estado estado) =>
        ReferenceEquals(referencia, estado) || (estado.Id != 0 && id == estado.Id);
}
