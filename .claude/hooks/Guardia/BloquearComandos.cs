using System.Text.RegularExpressions;

namespace Guardia;

/// <summary>
/// Reglas de denegación que un prefijo de permissions no puede expresar. Cada regla devuelve el motivo
/// (en español, con la alternativa) o null. Se evalúa el texto original y otra copia sin comillas, para
/// que <c>r""m -rf</c> o <c>cat ".env"</c> no esquiven la regla.
/// </summary>
public static class BloquearComandos
{
    private static readonly Regex Comillas = new(@"['""`^]");
    private static readonly Regex Drop = new(
        @"\bDROP\s+(TABLE|DATABASE|SCHEMA|INDEX|VIEW|COLUMN|USER|ROLE|TRIGGER|PROCEDURE|FUNCTION|SEQUENCE)\b",
        RegexOptions.IgnoreCase);
    private static readonly Regex TruncateTabla = new(@"\bTRUNCATE\s+TABLE\b", RegexOptions.IgnoreCase);
    private static readonly Regex TruncateMayusculas = new(@"\bTRUNCATE\s+[""'\[`]?[A-Za-z_]");
    private static readonly Regex ArchivoEnv = new(@"(?<![\w.-])\.env(?:\.[\w-]+)*(?![\w.-])");
    private static readonly string[] EjemplosEnv = [".example", ".sample", ".template", ".dist"];
    private static readonly Regex DirectoryDelete = new(@"Directory\]::Delete\([^)]*,\s*\$?true", RegexOptions.IgnoreCase);
    private static readonly Regex ForzadoCorto = new(@"^-[a-zA-Z]*f[a-zA-Z]*$");

    public static string? Motivo(EntradaHook entrada)
    {
        var variantes = new[] { entrada.Comando, Comillas.Replace(entrada.Comando, "") }.Distinct();
        foreach (var texto in variantes)
        {
            var motivo = MotivoSql(texto) ?? MotivoEnv(texto) ?? MotivoDirectoryDelete(texto) ?? MotivoPorSegmento(texto, entrada.Cwd);
            if (motivo is not null) return motivo;
        }
        return null;
    }

    private static string? MotivoSql(string texto) =>
        Drop.IsMatch(texto) || TruncateTabla.IsMatch(texto) || TruncateMayusculas.IsMatch(texto)
            ? "Bloqueado: el comando contiene DROP o TRUNCATE. Estas sentencias destruyen datos. Cambia el esquema desde el código (EnsureCreated y Sembrador) o pide a la persona responsable que lo ejecute a mano."
            : null;

    private static string? MotivoEnv(string texto) =>
        ArchivoEnv.Matches(texto).Any(m => !EjemplosEnv.Any(s => m.Value.EndsWith(s, StringComparison.OrdinalIgnoreCase)))
            ? "Bloqueado: el comando toca un archivo .env, que guarda secretos. Pide el nombre de la variable que necesitas o lee el archivo de ejemplo (.env.example)."
            : null;

    private static string? MotivoDirectoryDelete(string texto) =>
        DirectoryDelete.IsMatch(texto)
            ? "Bloqueado: Directory.Delete con recursión. Borra los archivos concretos con rm o Remove-Item, sin -r/-Recurse."
            : null;

    private static string? MotivoPorSegmento(string texto, string cwd)
    {
        foreach (var t in Comando.Segmentos(texto))
        {
            if (Comando.EsBorradoRecursivo(t))
                return "Bloqueado: borrado recursivo (rm -r, Remove-Item -Recurse, rd /s, find -delete). Borra los archivos concretos uno por uno o pide a la persona responsable que lo haga.";
            if (MotivoPush(t, cwd) is { } push) return push;
        }
        return null;
    }

    private static string? MotivoPush(string[] t, string cwd)
    {
        for (var i = 0; i < t.Length; i++)
        {
            if (Comando.Nombre(t[i]) != "git" || !Comando.EsComando(t, i)) continue;
            var (j, carpeta) = SaltarOpcionesGlobales(t, i + 1, cwd);
            if (j >= t.Length || t[j] != "push") continue;
            if (MotivoArgumentosPush(t[(j + 1)..], carpeta) is { } motivo) return motivo;
        }
        return null;
    }

    // `git -C carpeta -c clave=valor push ...`: devuelve la posición del subcomando y la carpeta efectiva.
    private static (int Posicion, string Carpeta) SaltarOpcionesGlobales(string[] t, int j, string cwd)
    {
        var carpeta = cwd;
        while (j < t.Length && t[j].StartsWith('-'))
        {
            var llevaValor = t[j] is "-C" or "-c" or "--git-dir" or "--work-tree" or "--namespace";
            if (t[j] == "-C" && j + 1 < t.Length) carpeta = Path.GetFullPath(t[j + 1], cwd);
            j += llevaValor ? 2 : 1;
        }
        return (j, carpeta);
    }

    private static string? MotivoArgumentosPush(string[] args, string carpeta)
    {
        if (args.Any(a => a == "-f" || a.StartsWith("--force") || ForzadoCorto.IsMatch(a)))
            return "Bloqueado: push forzado (--force, -f, --force-with-lease). Reescribe el historial compartido. Haz un push normal o una rama nueva.";

        var posicionales = args.Where(a => !a.StartsWith('-')).ToArray();
        if (posicionales.Any(a => a.StartsWith('+')))
            return "Bloqueado: el refspec con «+» fuerza el push. Usa un refspec sin «+».";
        if (args.Any(a => a is "--all" or "--mirror"))
            return "Bloqueado: --all/--mirror empuja también main. Empuja la rama de trabajo por su nombre.";

        // Sin refspec explícito se empuja la rama actual.
        foreach (var destino in posicionales.Skip(1).Select(Destino).DefaultIfEmpty("HEAD"))
        {
            var rama = destino is "HEAD" or "@" ? Git.RamaActual(carpeta) : destino;
            if (rama is "main" or "master")
                return $"Bloqueado: push a {rama}. Empuja una rama de trabajo y abre un pull request.";
        }
        return null;
    }

    // origen:destino -> destino; quita «+» y «refs/heads/».
    private static string Destino(string refspec)
    {
        var d = refspec.TrimStart('+');
        var dosPuntos = d.LastIndexOf(':');
        if (dosPuntos >= 0) d = d[(dosPuntos + 1)..];
        return d.StartsWith("refs/heads/") ? d["refs/heads/".Length..] : d;
    }
}
