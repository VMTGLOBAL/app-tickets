using System.Text.RegularExpressions;

namespace Guardia;

/// <summary>
/// Pide confirmación al borrar archivos que están versionados en git o que ya existían al empezar la
/// sesión (marca de <see cref="MarcaSesion"/>). Un archivo creado durante la sesión y sin versionar se borra sin preguntar.
/// </summary>
public static class ConfirmarBorrado
{
    private static readonly HashSet<string> Borradores = ["rm", "rmdir", "rd", "del", "erase", "remove-item", "ri", "unlink"];
    private static readonly HashSet<string> BorradoresCmd = ["rd", "rmdir", "del", "erase"];
    private static readonly Regex RutaGitBash = new(@"^/([a-zA-Z])/");

    public static string? Motivo(EntradaHook entrada)
    {
        var inicio = MarcaSesion.Leer(entrada.SesionId);
        var avisos = new List<string>();

        foreach (var t in Comando.Segmentos(entrada.Comando))
        {
            var (objetivos, origenDesconocido) = ObjetivosDeBorrado(t);
            if (origenDesconocido) avisos.Add("no se puede saber qué archivos borra (xargs, find -delete o variables)");
            foreach (var objetivo in objetivos) avisos.AddRange(Evaluar(objetivo, entrada.Cwd, inicio));
        }

        return avisos.Count == 0
            ? null
            : "Confirma el borrado: " + string.Join("; ", avisos.Distinct().Take(6)) + ".";
    }

    // Devuelve los destinos que el comando borra y si hay alguno que no se puede resolver con el texto.
    private static (List<string> Objetivos, bool OrigenDesconocido) ObjetivosDeBorrado(string[] t)
    {
        var objetivos = new List<string>();
        var desconocido = false;
        for (var i = 0; i < t.Length; i++)
        {
            var nombre = Comando.Nombre(t[i]);
            var esGitRm = nombre == "git" && Comando.EsComando(t, i) && t.Skip(i + 1).FirstOrDefault(a => !a.StartsWith('-')) == "rm";
            if (nombre == "find" && Comando.EnPosicionDeComando(t, i) && BorraConFind(t, i))
            {
                objetivos.AddRange(t.Skip(i + 1).TakeWhile(a => !a.StartsWith('-') && a != "!"));
                desconocido = true;
            }
            else if (Borradores.Contains(nombre) && Comando.EsComando(t, i) || esGitRm)
            {
                var argumentos = t.Skip(i + 1).Where(a => !EsOpcion(nombre, a)).ToList();
                if (esGitRm) argumentos.Remove("rm");
                objetivos.AddRange(argumentos);
                if (t.Take(i).Any(x => Comando.Nombre(x) == "xargs")) desconocido = true;
            }
        }
        return (objetivos, desconocido);
    }

    private static bool BorraConFind(string[] t, int i) =>
        t.Skip(i).Contains("-delete")
        || t.Skip(i).Zip(t.Skip(i + 1)).Any(par => par.First is "-exec" or "-execdir" or "-ok" or "-okdir" && Borradores.Contains(Comando.Nombre(par.Second)));

    private static bool EsOpcion(string comando, string argumento) =>
        argumento.StartsWith('-') || (BorradoresCmd.Contains(comando) && argumento.Length == 2 && argumento.StartsWith('/'));

    private static IEnumerable<string> Evaluar(string objetivo, string cwd, DateTime? inicio)
    {
        if (objetivo.IndexOfAny(['$', '%', '`']) >= 0 || objetivo.StartsWith('~'))
        {
            yield return $"«{objetivo}» usa variables o ~ y no se puede resolver";
            yield break;
        }

        var rutas = Resolver(objetivo, cwd);
        if (rutas is null)
        {
            yield return $"«{objetivo}» tiene comodines en una carpeta intermedia y no se puede resolver";
            yield break;
        }

        foreach (var ruta in rutas)
        {
            var motivos = new List<string>();
            if (Git.EstaVersionada(ruta)) motivos.Add("versionado en git");
            if (EsAnteriorALaSesion(ruta, inicio))
                motivos.Add(inicio is null ? "no hay marca de sesión, se asume anterior" : "anterior al inicio de la sesión");
            if (motivos.Count > 0) yield return $"{Path.GetRelativePath(cwd, ruta)} ({string.Join(" y ", motivos)})";
        }
    }

    // Rutas existentes a las que apunta el objetivo; null si el comodín está en una carpeta intermedia.
    private static IEnumerable<string>? Resolver(string objetivo, string cwd)
    {
        var texto = RutaGitBash.Replace(objetivo, "$1:/");
        var ruta = Path.GetFullPath(texto, cwd);
        if (!texto.Contains('*') && !texto.Contains('?'))
            return File.Exists(ruta) || Directory.Exists(ruta) ? [ruta] : [];

        var carpeta = Path.GetDirectoryName(ruta);
        if (carpeta is null || carpeta.Contains('*') || carpeta.Contains('?')) return null;
        return Directory.Exists(carpeta)
            ? Directory.EnumerateFileSystemEntries(carpeta, Path.GetFileName(ruta)).ToList()
            : [];
    }

    private static bool EsAnteriorALaSesion(string ruta, DateTime? inicio)
    {
        if (inicio is null) return true;
        if (File.Exists(ruta)) return EsViejo(new FileInfo(ruta), inicio.Value);

        var carpeta = new DirectoryInfo(ruta);
        var opciones = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        return EsViejo(carpeta, inicio.Value) || carpeta.EnumerateFiles("*", opciones).Take(5000).Any(f => EsViejo(f, inicio.Value));
    }

    // Se usa la fecha más antigua entre creación y modificación: un archivo editado hoy pero creado ayer ya existía.
    private static bool EsViejo(FileSystemInfo f, DateTime inicio) =>
        (f.CreationTimeUtc < f.LastWriteTimeUtc ? f.CreationTimeUtc : f.LastWriteTimeUtc) < inicio;
}
