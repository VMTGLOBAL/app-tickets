namespace Viamatica.Tickets.Dominio.Entidades;

public class Usuario
{
    public int Id { get; set; }
    public string Alias { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Correo { get; set; } = "";
    public TipoUsuario Tipo { get; set; }
    public bool Activo { get; set; } = true;

    /// <summary>Reglas R10, R16 y R20: solo actúan y se asignan usuarios activos.</summary>
    public void ExigirActivo(string rol)
    {
        if (!Activo) throw new ErrorDominio($"{rol} debe ser un usuario activo: «{Alias}» está inactivo.");
    }
}
