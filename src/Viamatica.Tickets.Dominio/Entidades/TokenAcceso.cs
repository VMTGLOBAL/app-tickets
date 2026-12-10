namespace Viamatica.Tickets.Dominio.Entidades;

/// <summary>Un token de sesión o personal. Solo se guarda su hash.</summary>
public class TokenAcceso
{
    public const string NombreSesion = "Sesión web";
    public const int MinimoNombre = 3;
    public const int MaximoNombre = 40;
    public const int MaximoActivos = 5;
    private const int LargoPrefijo = 8;

    public static readonly TimeSpan DuracionSesion = TimeSpan.FromHours(12);
    private static readonly TimeSpan EntreUsos = TimeSpan.FromMinutes(5);

    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = "";
    public TipoToken Tipo { get; set; }
    public string Hash { get; set; } = "";
    public string Prefijo { get; set; } = "";
    public DateTime CreadoEl { get; set; }
    public DateTime? ExpiraEl { get; set; }
    public DateTime? UltimoUsoEl { get; set; }
    public bool Revocado { get; set; }

    /// <summary>Regla R22.</summary>
    public static TokenAcceso DeSesion(int usuarioId, string enClaro, string hash, DateTime fecha)
    {
        var token = Nuevo(usuarioId, NombreSesion, TipoToken.Sesion, enClaro, hash, fecha);
        token.ExpiraEl = fecha + DuracionSesion;
        return token;
    }

    /// <summary>Regla R23. No vence: lo revoca su dueño.</summary>
    public static TokenAcceso Personal(int usuarioId, string? nombre, string enClaro, string hash, DateTime fecha)
    {
        var limpio = Validar.Longitud(
            nombre, MinimoNombre, MaximoNombre, "El nombre del token debe tener de 3 a 40 caracteres.");
        // Con esos nombres, el historial no distinguiría lo hecho por una integración.
        if (EsReservado(limpio)) throw new ErrorDominio($"«{limpio}» está reservado: elige otro nombre para el token.");

        return Nuevo(usuarioId, limpio, TipoToken.Personal, enClaro, hash, fecha);
    }

    public bool EstaVigente(DateTime fecha) => !Revocado && (ExpiraEl is null || fecha < ExpiraEl);

    public void Revocar() => Revocado = true;

    /// <summary>Anota el uso como mucho una vez cada 5 minutos y dice si lo anotó.</summary>
    public bool RegistrarUso(DateTime fecha)
    {
        if (UltimoUsoEl is { } anterior && fecha - anterior < EntreUsos) return false;
        UltimoUsoEl = fecha;
        return true;
    }

    private static bool EsReservado(string nombre) =>
        new[] { NombreSesion, Ticket.ViaSemilla }.Contains(nombre, StringComparer.OrdinalIgnoreCase);

    private static TokenAcceso Nuevo(
        int usuarioId, string nombre, TipoToken tipo, string enClaro, string hash, DateTime fecha) => new()
    {
        UsuarioId = usuarioId,
        Nombre = nombre,
        Tipo = tipo,
        Hash = hash,
        Prefijo = enClaro[..LargoPrefijo],
        CreadoEl = fecha,
    };
}
