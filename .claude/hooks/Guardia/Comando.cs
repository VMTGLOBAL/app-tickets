using System.Text.RegularExpressions;

namespace Guardia;

/// <summary>
/// Divide una línea de comandos en segmentos y tokens. Como el texto se parte sin interpretar las
/// comillas, lo que va dentro de <c>bash -c "..."</c>, <c>xargs</c> o <c>find -exec</c> se analiza igual
/// que un comando suelto.
/// </summary>
public static class Comando
{
    // Palabras que pueden preceder al comando real sin cambiar qué se ejecuta.
    private static readonly HashSet<string> Envoltorios =
    [
        "sudo", "env", "command", "exec", "nohup", "time", "xargs", "busybox", "wsl", "start", "call",
        "bash", "sh", "zsh", "dash", "cmd", "powershell", "pwsh", "then", "do", "else",
    ];

    private static readonly HashSet<string> Borradores = ["rm", "rmdir", "rd", "del", "erase", "remove-item", "ri"];

    private static readonly Regex Separador = new(@"&&|\|\||[;|&\r\n]");
    private static readonly Regex AsignacionVariable = new(@"^\w+=");
    private static readonly Regex IndicadorUnix = new(@"^-[fiIdPvRr]*[Rr][fiIdPvRr]*$");
    private static readonly Regex IndicadorPowerShell = new(@"^-r(e(c(u(r(se?)?)?)?)?)?$", RegexOptions.IgnoreCase);

    public static IEnumerable<string[]> Segmentos(string texto) =>
        Separador.Split(texto).Select(Tokens).Where(t => t.Length > 0);

    private static string[] Tokens(string segmento) =>
        segmento.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(Limpiar)
            .Where(t => t != "")
            .ToArray();

    private static string Limpiar(string token)
    {
        var t = token.Trim('\'', '"', '`');
        if (t.StartsWith("$(")) t = t[2..];
        return t.Trim('(', ')', '{', '}').TrimStart('\\');
    }

    /// <summary>Nombre del ejecutable sin carpeta ni «.exe», en minúsculas.</summary>
    public static string Nombre(string token)
    {
        var nombre = Path.GetFileName(token).ToLowerInvariant();
        return nombre.EndsWith(".exe") ? nombre[..^4] : nombre;
    }

    /// <summary>El token i es el comando que se ejecuta: solo hay envoltorios, opciones o asignaciones antes.</summary>
    public static bool EnPosicionDeComando(string[] t, int i) => t.Take(i).All(EsPrefijo);

    /// <summary>Igual que <see cref="EnPosicionDeComando"/>, y además acepta lo que sigue a <c>find -exec</c>.</summary>
    public static bool EsComando(string[] t, int i) =>
        EnPosicionDeComando(t, i) || (i > 0 && t[i - 1] is "-exec" or "-execdir" or "-ok" or "-okdir");

    private static bool EsPrefijo(string x) =>
        x.StartsWith('-')
        || (x.Length <= 3 && x.StartsWith('/'))
        || AsignacionVariable.IsMatch(x)
        || x.All(char.IsDigit)
        || Envoltorios.Contains(Nombre(x));

    /// <summary>rm -r/-rf, Remove-Item -Recurse, rd /s, del /s y find -delete.</summary>
    public static bool EsBorradoRecursivo(string[] t)
    {
        for (var i = 0; i < t.Length; i++)
        {
            var nombre = Nombre(t[i]);
            if (nombre == "find" && EnPosicionDeComando(t, i) && t.Skip(i).Contains("-delete")) return true;
            if (!Borradores.Contains(nombre) || !EsComando(t, i)) continue;
            if (t.Skip(i + 1).Any(EsIndicadorRecursivo)) return true;
        }
        return false;
    }

    private static bool EsIndicadorRecursivo(string a) =>
        a == "--recursive"
        || a.Equals("/s", StringComparison.OrdinalIgnoreCase)
        || IndicadorUnix.IsMatch(a)
        || IndicadorPowerShell.IsMatch(a);
}
