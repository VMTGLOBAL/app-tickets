namespace Viamatica.Tickets.Dominio.Entidades;

public class Usuario
{
    public int Id { get; set; }
    public string Alias { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Correo { get; set; } = "";
    public TipoUsuario Tipo { get; set; }
    public bool Activo { get; set; } = true;

    public static Usuario Crear(string? alias, string? nombre, string? correo, TipoUsuario tipo, bool activo)
    {
        if (string.IsNullOrEmpty(alias) || alias.Length > 50 || alias.Any(c => char.IsWhiteSpace(c) || char.IsUpper(c)))
        {
            throw new ErrorDominio($"El alias «{alias}» debe tener de 1 a 50 caracteres, en minúsculas y sin espacios.");
        }

        return new Usuario
        {
            Alias = alias,
            Nombre = Validar.Longitud(nombre, 1, 100, $"El usuario «{alias}» necesita un nombre de hasta 100 caracteres."),
            Correo = Validar.Longitud(correo, 0, 200, $"El correo de «{alias}» admite hasta 200 caracteres."),
            Tipo = tipo,
            Activo = activo,
        };
    }

    /// <summary>Reglas R10, R16 y R20: solo actúan y se asignan usuarios activos.</summary>
    public void ExigirActivo(string rol)
    {
        if (!Activo) throw new ErrorDominio($"{rol} debe ser un usuario activo: «{Alias}» está inactivo.");
    }
}
