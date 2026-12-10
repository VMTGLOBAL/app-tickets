using System.Diagnostics;

namespace Guardia;

/// <summary>Consultas de solo lectura a git. Devuelven null si git falla o la carpeta no es un repositorio.</summary>
public static class Git
{
    public static string? Ejecutar(string carpeta, params string[] argumentos)
    {
        try
        {
            var inicio = new ProcessStartInfo("git")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            inicio.ArgumentList.Add("-C");
            inicio.ArgumentList.Add(carpeta);
            foreach (var argumento in argumentos) inicio.ArgumentList.Add(argumento);

            using var proceso = Process.Start(inicio);
            if (proceso is null) return null;
            var salida = proceso.StandardOutput.ReadToEndAsync();
            proceso.StandardError.ReadToEndAsync();
            if (!proceso.WaitForExit(5000))
            {
                proceso.Kill();
                return null;
            }
            return proceso.ExitCode == 0 ? salida.Result.Trim() : null;
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    public static string? RamaActual(string carpeta) => Ejecutar(carpeta, "branch", "--show-current");

    /// <summary>La ruta (archivo, o cualquier archivo dentro de una carpeta) está versionada.</summary>
    public static bool EstaVersionada(string ruta)
    {
        var carpeta = Directory.Exists(ruta) ? ruta : Path.GetDirectoryName(ruta);
        return carpeta is not null && !string.IsNullOrEmpty(Ejecutar(carpeta, "ls-files", "--", ruta));
    }
}
