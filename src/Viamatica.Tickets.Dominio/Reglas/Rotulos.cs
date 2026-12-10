namespace Viamatica.Tickets.Dominio.Reglas;

/// <summary>Texto que ve una persona para cada valor de las enumeraciones.</summary>
public static class Rotulos
{
    private static readonly Dictionary<Enum, string> Especiales = new()
    {
        [Prioridad.Critica] = "Crítica",
        [CategoriaEstado.PorHacer] = "Por hacer",
        [CategoriaEstado.EnCurso] = "En curso",
        [TipoUsuario.Integracion] = "Integración",
    };

    public static string De(Enum valor) => Especiales.GetValueOrDefault(valor) ?? valor.ToString();
}
