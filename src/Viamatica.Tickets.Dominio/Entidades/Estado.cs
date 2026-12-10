namespace Viamatica.Tickets.Dominio.Entidades;

public class Estado
{
    public int Id { get; set; }
    public int ProyectoId { get; set; }
    public string Nombre { get; set; } = "";
    public CategoriaEstado Categoria { get; set; }
    public int Orden { get; set; }
    public bool EsInicial { get; set; }

    /// <summary>Regla R12: se pide resolución al entrar en la categoría Hecho.</summary>
    public bool ExigeResolucionHacia(Estado destino) =>
        Categoria != CategoriaEstado.Hecho && destino.Categoria == CategoriaEstado.Hecho;

    /// <summary>Regla R13: se pide motivo al salir de la categoría Hecho.</summary>
    public bool ExigeMotivoHacia(Estado destino) =>
        Categoria == CategoriaEstado.Hecho && destino.Categoria != CategoriaEstado.Hecho;
}
