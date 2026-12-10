using System.Globalization;

namespace Guardia;

/// <summary>
/// Marca con la hora de inicio de cada sesión, escrita por el hook SessionStart. Vive en la carpeta
/// temporal del sistema para no ensuciar el repositorio. Si la sesión se reanuda, se conserva la marca original.
/// </summary>
public static class MarcaSesion
{
    private static string Carpeta => Path.Combine(Path.GetTempPath(), "claude-guardia");

    private static string Archivo(string sesionId)
    {
        var nombre = string.Concat(sesionId.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        return Path.Combine(Carpeta, nombre + ".sesion");
    }

    public static void Escribir(string sesionId)
    {
        if (sesionId == "") return;
        Directory.CreateDirectory(Carpeta);
        var archivo = Archivo(sesionId);
        if (!File.Exists(archivo)) File.WriteAllText(archivo, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        LimpiarMarcasViejas();
    }

    /// <summary>Hora UTC de inicio, o null si no hay marca (el hook SessionStart no corrió para esta sesión).</summary>
    public static DateTime? Leer(string sesionId)
    {
        if (sesionId == "" || !File.Exists(Archivo(sesionId))) return null;
        var texto = File.ReadAllText(Archivo(sesionId));
        return DateTime.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var fecha)
            ? fecha.ToUniversalTime()
            : null;
    }

    private static void LimpiarMarcasViejas()
    {
        var limite = DateTime.UtcNow.AddDays(-7);
        foreach (var archivo in Directory.EnumerateFiles(Carpeta, "*.sesion"))
            if (File.GetLastWriteTimeUtc(archivo) < limite) File.Delete(archivo);
    }
}
