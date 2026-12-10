namespace Viamatica.Tickets.Dominio.Entidades;

public class Comentario
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public int AutorId { get; set; }
    public string Via { get; set; } = "";
    public string Texto { get; set; } = "";
    public DateTime Fecha { get; set; }
}
