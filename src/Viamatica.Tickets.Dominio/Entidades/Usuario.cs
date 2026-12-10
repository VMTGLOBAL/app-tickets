namespace Viamatica.Tickets.Dominio.Entidades;

public class Usuario
{
    public const int MinimoClave = 8;

    public int Id { get; set; }
    public string Alias { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Correo { get; set; } = "";
    public string HashClave { get; set; } = "";
    public bool EsAdministrador { get; set; }
    public bool Activo { get; set; } = true;

    public bool PuedeIngresar => Activo && HashClave.Length > 0;

    public static Usuario Crear(string? alias, string? nombre, string? correo, bool esAdministrador, bool activo)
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
            EsAdministrador = esAdministrador,
            Activo = activo,
        };
    }

    /// <summary>Regla R21: la clave se valida en claro, antes de pedir su hash.</summary>
    public static string ValidarClave(string? clave)
    {
        if (clave is null || clave.Length < MinimoClave)
        {
            throw new ErrorDominio("La clave debe tener al menos 8 caracteres.");
        }

        return clave;
    }

    public void AsignarClave(string hash) => HashClave = hash;

    /// <summary>Reglas R10, R16 y R20: solo actúan y se asignan usuarios activos.</summary>
    public void ExigirActivo(string rol)
    {
        if (!Activo) throw new ErrorDominio($"{rol} debe ser un usuario activo: «{Alias}» está inactivo.");
    }
}
