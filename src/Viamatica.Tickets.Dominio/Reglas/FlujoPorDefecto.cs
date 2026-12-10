namespace Viamatica.Tickets.Dominio.Reglas;

/// <summary>Flujo con el que nace un proyecto (regla R2).</summary>
public static class FlujoPorDefecto
{
    public static void Aplicar(Proyecto proyecto)
    {
        proyecto.AgregarEstado("Por hacer", CategoriaEstado.PorHacer).EsInicial = true;
        proyecto.AgregarEstado("En curso", CategoriaEstado.EnCurso);
        proyecto.AgregarEstado("En revisión", CategoriaEstado.EnCurso);
        proyecto.AgregarEstado("Hecho", CategoriaEstado.Hecho);

        proyecto.AgregarTransicion("Iniciar", "Por hacer", "En curso");
        proyecto.AgregarTransicion("Detener", "En curso", "Por hacer");
        proyecto.AgregarTransicion("Enviar a revisión", "En curso", "En revisión");
        proyecto.AgregarTransicion("Devolver", "En revisión", "En curso");
        proyecto.AgregarTransicion("Aprobar", "En revisión", "Hecho");
        proyecto.AgregarTransicion("Resolver", "En curso", "Hecho");
        proyecto.AgregarTransicion("Reabrir", "Hecho", "Por hacer");
    }
}
