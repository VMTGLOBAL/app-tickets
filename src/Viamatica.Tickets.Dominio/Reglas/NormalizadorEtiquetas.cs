using System.Globalization;
using System.Text;

namespace Viamatica.Tickets.Dominio.Reglas;

public static class NormalizadorEtiquetas
{
    private const char Virgulilla = '̃';

    /// <summary>Minúsculas, sin tildes y con los espacios como guion. La «ñ» se conserva.</summary>
    public static string Normalizar(string? nombre)
    {
        var sinTildes = QuitarTildes((nombre ?? "").Trim().ToLowerInvariant());
        return string.Join('-', sinTildes.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static string QuitarTildes(string texto)
    {
        var resultado = new StringBuilder();
        foreach (var letra in texto.Normalize(NormalizationForm.FormD))
        {
            var esMarca = CharUnicodeInfo.GetUnicodeCategory(letra) == UnicodeCategory.NonSpacingMark;
            var formaEnie = letra == Virgulilla && resultado.Length > 0 && resultado[^1] == 'n';
            if (!esMarca || formaEnie) resultado.Append(letra);
        }

        return resultado.ToString().Normalize(NormalizationForm.FormC);
    }
}
