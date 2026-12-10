namespace Viamatica.Tickets.Dominio.Entidades;

public class CambioTicket
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public int AutorId { get; set; }
    public string Via { get; set; } = "";
    public DateTime Fecha { get; set; }
    public string Campo { get; set; } = "";
    public string ValorAnterior { get; set; } = "";
    public string ValorNuevo { get; set; } = "";
}
