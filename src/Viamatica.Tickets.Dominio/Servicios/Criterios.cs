namespace Viamatica.Tickets.Dominio.Servicios;

/// <summary>Traduce los filtros que escribe una persona (alias, etiqueta) a criterios de consulta.</summary>
internal static class Criterios
{
    private const string Ninguno = "ninguno";

    public static async Task<CriteriosTickets> DesdeAsync(FiltroTickets filtro, IRepositorioUsuarios usuarios)
    {
        var sinResponsable = string.Equals(filtro.Responsable?.Trim(), Ninguno, StringComparison.OrdinalIgnoreCase);
        var responsable = sinResponsable || string.IsNullOrWhiteSpace(filtro.Responsable)
            ? null
            : await usuarios.UsuarioAsync(filtro.Responsable);
        var etiqueta = NormalizadorEtiquetas.Normalizar(filtro.Etiqueta);

        return new CriteriosTickets
        {
            Tipo = filtro.Tipo,
            Prioridad = filtro.Prioridad,
            ResponsableId = responsable?.Id,
            SinResponsable = sinResponsable,
            Etiqueta = etiqueta.Length == 0 ? null : etiqueta,
            Texto = string.IsNullOrWhiteSpace(filtro.Texto) ? null : filtro.Texto.Trim(),
        };
    }
}
