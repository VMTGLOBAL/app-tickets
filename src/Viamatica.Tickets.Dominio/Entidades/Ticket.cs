using System.Text.RegularExpressions;

namespace Viamatica.Tickets.Dominio.Entidades;

/// <summary>Raíz de agregado. Todo cambio pasa por un método que lo deja en el historial.</summary>
public class Ticket
{
    public const int MinimoTitulo = 5;
    public const int MaximoTitulo = 150;
    public const int MaximoDescripcion = 8000;
    public const int MaximoEtiquetas = 8;
    public const int MaximoEtiqueta = 30;
    public const int MinimoNota = 10;
    public const int MaximoNota = 4000;

    /// <summary>La vía de lo que carga el sembrador.</summary>
    public const string ViaSemilla = "Semilla";

    private const string SinResponsable = "Sin responsable";

    private static readonly Regex FormatoCommit = new(@"^[0-9a-fA-F]{7,40}\z");

    public int Id { get; set; }
    public int ProyectoId { get; set; }
    public int Numero { get; set; }
    public string Clave { get; set; } = "";
    public TipoTicket Tipo { get; set; }
    public string Titulo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public Prioridad Prioridad { get; set; } = Prioridad.Media;
    public int EstadoId { get; set; }
    public int InformanteId { get; set; }
    public int? ResponsableId { get; set; }
    public int Orden { get; set; }
    public DateTime CreadoEl { get; set; }
    public DateTime ActualizadoEl { get; set; }
    public DateTime? ResueltoEl { get; set; }
    public string Resolucion { get; set; } = "";
    public string CommitSolucion { get; set; } = "";
    public List<EtiquetaTicket> Etiquetas { get; set; } = [];
    public List<Comentario> Comentarios { get; set; } = [];
    public List<CambioTicket> Historial { get; set; } = [];

    /// <summary>Regla R8. Los datos se validan antes de tomar el número del proyecto.</summary>
    public static Ticket Crear(
        Proyecto proyecto, CrearTicketSolicitud datos, Usuario informante, int orden, DateTime fecha,
        Usuario? responsable = null)
    {
        proyecto.AsegurarActivo();
        informante.ExigirActivo("El informante");
        responsable?.ExigirActivo("El responsable");
        var titulo = ValidarTitulo(datos.Titulo);
        var descripcion = ValidarDescripcion(datos.Descripcion);
        var etiquetas = ValidarEtiquetas(datos.Etiquetas ?? []);
        var numero = proyecto.TomarNumero();

        return new Ticket
        {
            ProyectoId = proyecto.Id,
            Numero = numero,
            Clave = $"{proyecto.Clave}-{numero}",
            Tipo = datos.Tipo,
            Titulo = titulo,
            Descripcion = descripcion,
            Prioridad = datos.Prioridad ?? Prioridad.Media,
            EstadoId = proyecto.EstadoInicial().Id,
            InformanteId = informante.Id,
            ResponsableId = responsable?.Id,
            Orden = orden,
            CreadoEl = fecha,
            ActualizadoEl = fecha,
            Etiquetas = etiquetas.Select(n => new EtiquetaTicket { Nombre = n }).ToList(),
        };
    }

    /// <summary>Carga un ticket existente con las mismas reglas que se le exigirían al crearlo y resolverlo.</summary>
    public static Ticket Importar(Proyecto proyecto, TicketImportado datos)
    {
        if (datos.Numero < 1) throw new ErrorDominio("El número del ticket empieza en 1.");
        datos.Informante.ExigirActivo("El informante");
        datos.Responsable?.ExigirActivo("El responsable");
        var estado = proyecto.EstadoPorNombre(datos.Estado);

        var ticket = new Ticket
        {
            ProyectoId = proyecto.Id,
            Numero = datos.Numero,
            Clave = $"{proyecto.Clave}-{datos.Numero}",
            Tipo = datos.Tipo,
            Titulo = ValidarTitulo(datos.Titulo),
            Descripcion = ValidarDescripcion(datos.Descripcion),
            Prioridad = datos.Prioridad,
            EstadoId = estado.Id,
            InformanteId = datos.Informante.Id,
            ResponsableId = datos.Responsable?.Id,
            Orden = datos.Orden,
            CreadoEl = datos.CreadoEl,
            ActualizadoEl = datos.ResueltoEl > datos.CreadoEl ? datos.ResueltoEl.Value : datos.CreadoEl,
            Etiquetas = ValidarEtiquetas(datos.Etiquetas ?? []).Select(n => new EtiquetaTicket { Nombre = n }).ToList(),
        };
        ticket.CargarResolucion(estado, datos);
        proyecto.SiguienteNumero = Math.Max(proyecto.SiguienteNumero, datos.Numero + 1);
        return ticket;
    }

    public void CambiarTitulo(Proyecto proyecto, string titulo, Actor actor, DateTime fecha)
    {
        AsegurarEditable(proyecto);
        var nuevo = ValidarTitulo(titulo);
        if (nuevo == Titulo) return;
        Registrar("Título", Titulo, nuevo, actor, fecha);
        Titulo = nuevo;
    }

    public void CambiarDescripcion(Proyecto proyecto, string descripcion, Actor actor, DateTime fecha)
    {
        AsegurarEditable(proyecto);
        var nueva = ValidarDescripcion(descripcion);
        if (nueva == Descripcion) return;
        Registrar("Descripción", Descripcion, nueva, actor, fecha);
        Descripcion = nueva;
    }

    public void CambiarTipo(Proyecto proyecto, TipoTicket tipo, Actor actor, DateTime fecha)
    {
        AsegurarEditable(proyecto);
        if (tipo == Tipo) return;
        Registrar("Tipo", Rotulos.De(Tipo), Rotulos.De(tipo), actor, fecha);
        Tipo = tipo;
    }

    public void CambiarPrioridad(Proyecto proyecto, Prioridad prioridad, Actor actor, DateTime fecha)
    {
        AsegurarEditable(proyecto);
        if (prioridad == Prioridad) return;
        Registrar("Prioridad", Rotulos.De(Prioridad), Rotulos.De(prioridad), actor, fecha);
        Prioridad = prioridad;
    }

    /// <summary><paramref name="anterior"/> solo sirve para nombrar en el historial a quien deja el ticket.</summary>
    public void Asignar(Proyecto proyecto, Usuario? nuevo, Usuario? anterior, Actor actor, DateTime fecha)
    {
        AsegurarEditable(proyecto);
        if (nuevo?.Id == ResponsableId) return;
        nuevo?.ExigirActivo("El responsable");
        Registrar("Responsable", anterior?.Nombre ?? SinResponsable, nuevo?.Nombre ?? SinResponsable, actor, fecha);
        ResponsableId = nuevo?.Id;
    }

    public void CambiarEtiquetas(Proyecto proyecto, IEnumerable<string> etiquetas, Actor actor, DateTime fecha)
    {
        AsegurarEditable(proyecto);
        var nuevas = ValidarEtiquetas(etiquetas);
        var actuales = Etiquetas.Select(e => e.Nombre).ToList();
        if (actuales.ToHashSet().SetEquals(nuevas)) return;

        Registrar("Etiquetas", Unir(actuales), Unir(nuevas), actor, fecha);
        // Por diferencia: quitar y volver a poner la misma etiqueta rompería el seguimiento de EF.
        Etiquetas.RemoveAll(e => !nuevas.Contains(e.Nombre));
        Etiquetas.AddRange(nuevas.Except(actuales).Select(n => new EtiquetaTicket { TicketId = Id, Nombre = n }));
    }

    /// <summary>Reglas R11, R12, R13 y R18.</summary>
    public void CambiarEstado(
        Proyecto proyecto, TransicionSolicitud solicitud, int orden, Actor actor, DateTime fecha)
    {
        proyecto.AsegurarActivo();
        var origen = proyecto.EstadoPorId(EstadoId);
        var destino = proyecto.EstadoPorNombre(solicitud.EstadoDestino);
        ExigirTransicion(proyecto, origen, destino);

        if (origen.ExigeResolucionHacia(destino)) Resolver(solicitud.Resolucion, solicitud.Commit, fecha);
        if (origen.ExigeMotivoHacia(destino)) Reabrir(solicitud.Motivo, actor, fecha);

        Registrar("Estado", origen.Nombre, destino.Nombre, actor, fecha);
        EstadoId = destino.Id;
        Orden = orden;
    }

    /// <summary>Reglas R7 y R16. Un ticket resuelto sí admite comentarios (R14).</summary>
    public void Comentar(Proyecto proyecto, string texto, Usuario autor, string via, DateTime fecha)
    {
        proyecto.AsegurarActivo();
        autor.ExigirActivo("El autor del comentario");
        var limpio = Validar.Longitud(texto, 1, MaximoNota, "El comentario debe tener de 1 a 4.000 caracteres.");
        AgregarComentario(limpio, autor.Id, via, fecha);
    }

    private void AsegurarEditable(Proyecto proyecto)
    {
        proyecto.AsegurarActivo();
        if (proyecto.EstadoPorId(EstadoId).Categoria == CategoriaEstado.Hecho)
        {
            throw new ErrorDominio($"El ticket {Clave} está resuelto: reábrelo para cambiar sus datos. Sí puedes comentarlo.");
        }
    }

    private static void ExigirTransicion(Proyecto proyecto, Estado origen, Estado destino)
    {
        var salidas = proyecto.Transiciones.Where(t => t.SaleDe(origen)).ToList();
        if (salidas.Any(t => t.LlegaA(destino))) return;

        var posibles = proyecto.Estados.Where(e => salidas.Any(t => t.LlegaA(e))).OrderBy(e => e.Orden);
        var ayuda = salidas.Count == 0
            ? $"Desde «{origen.Nombre}» no sale ninguna transición."
            : $"Desde «{origen.Nombre}» puedes pasar a: {string.Join(", ", posibles.Select(e => e.Nombre))}.";
        throw new ErrorDominio($"No hay una transición de «{origen.Nombre}» a «{destino.Nombre}». {ayuda}");
    }

    private void Resolver(string? resolucion, string? commit, DateTime fecha)
    {
        var nota = ValidarNota(
            resolucion,
            "Pasar a Hecho exige una nota de resolución de al menos 10 caracteres.",
            "La nota de resolución admite hasta 4.000 caracteres.");
        var hash = ValidarCommit(commit);

        Resolucion = nota;
        CommitSolucion = hash;
        ResueltoEl = fecha;
    }

    private void CargarResolucion(Estado estado, TicketImportado datos)
    {
        if (estado.Categoria == CategoriaEstado.Hecho)
        {
            var fecha = datos.ResueltoEl
                ?? throw new ErrorDominio("Un ticket en Hecho necesita su fecha de resolución.");
            Resolver(datos.Resolucion, datos.Commit, fecha);
            return;
        }

        if (datos.ResueltoEl is not null || !string.IsNullOrWhiteSpace(datos.Resolucion)
            || !string.IsNullOrWhiteSpace(datos.Commit))
        {
            throw new ErrorDominio("Solo un ticket en Hecho lleva resolución, commit o fecha de resolución.");
        }
    }

    private void Reabrir(string? motivo, Actor actor, DateTime fecha)
    {
        var texto = ValidarNota(
            motivo,
            "Reabrir un ticket exige un motivo de al menos 10 caracteres.",
            "El motivo admite hasta 4.000 caracteres.");

        AgregarComentario(texto, actor.UsuarioId, actor.Via, fecha);
        Resolucion = "";
        CommitSolucion = "";
        ResueltoEl = null;
    }

    private void AgregarComentario(string texto, int autorId, string via, DateTime fecha)
    {
        Comentarios.Add(new Comentario { TicketId = Id, AutorId = autorId, Via = via, Texto = texto, Fecha = fecha });
        ActualizadoEl = fecha;
    }

    private void Registrar(string campo, string anterior, string nuevo, Actor actor, DateTime fecha)
    {
        Historial.Add(new CambioTicket
        {
            TicketId = Id,
            AutorId = actor.UsuarioId,
            Via = actor.Via,
            Fecha = fecha,
            Campo = campo,
            ValorAnterior = anterior,
            ValorNuevo = nuevo,
        });
        ActualizadoEl = fecha;
    }

    private static string ValidarTitulo(string? titulo) =>
        Validar.Longitud(titulo, MinimoTitulo, MaximoTitulo, "El título debe tener de 5 a 150 caracteres.");

    private static string ValidarDescripcion(string? descripcion) =>
        Validar.Longitud(descripcion, 0, MaximoDescripcion, "La descripción admite hasta 8.000 caracteres.");

    private static string ValidarNota(string? texto, string mensajeCorto, string mensajeLargo)
    {
        var limpio = Validar.Longitud(texto, MinimoNota, int.MaxValue, mensajeCorto);
        return Validar.Longitud(limpio, MinimoNota, MaximoNota, mensajeLargo);
    }

    private static string ValidarCommit(string? commit)
    {
        var limpio = (commit ?? "").Trim();
        if (limpio.Length > 0 && !FormatoCommit.IsMatch(limpio))
        {
            throw new ErrorDominio("El commit debe tener de 7 a 40 caracteres hexadecimales (0-9, a-f), o déjalo vacío.");
        }

        return limpio;
    }

    /// <summary>Regla R15: normaliza, quita repetidas y limita la cantidad.</summary>
    private static List<string> ValidarEtiquetas(IEnumerable<string> etiquetas)
    {
        var nombres = etiquetas.Select(NormalizadorEtiquetas.Normalizar).Where(n => n.Length > 0).Distinct().ToList();
        if (nombres.FirstOrDefault(n => n.Length > MaximoEtiqueta) is { } larga)
        {
            throw new ErrorDominio($"La etiqueta «{larga}» supera los 30 caracteres. Acórtala.");
        }

        if (nombres.Count > MaximoEtiquetas) throw new ErrorDominio("Un ticket admite como máximo 8 etiquetas.");
        return nombres;
    }

    private static string Unir(IEnumerable<string> etiquetas) => string.Join(", ", etiquetas.Order());
}
