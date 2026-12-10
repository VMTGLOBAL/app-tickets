using System.Text.RegularExpressions;

namespace Viamatica.Tickets.Dominio.Entidades;

/// <summary>Raíz de agregado: es dueño de su flujo de estados.</summary>
public class Proyecto
{
    public const int MaximoNombre = 100;
    public const int MaximoDescripcion = 2000;
    public const int MaximoNombreFlujo = 50;

    private static readonly Regex FormatoClave = new(@"^[A-Z]{2,10}\z");

    public int Id { get; set; }
    public string Clave { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int LiderId { get; set; }
    public int SiguienteNumero { get; set; } = 1;
    public bool Archivado { get; set; }
    public List<Estado> Estados { get; set; } = [];
    public List<Transicion> Transiciones { get; set; } = [];

    public static Proyecto Crear(string clave, string nombre, string? descripcion, Usuario lider)
    {
        var proyecto = SinFlujo(clave, nombre, descripcion, lider);
        FlujoPorDefecto.Aplicar(proyecto);
        return proyecto;
    }

    /// <summary>Para cargar un proyecto que trae su propio flujo. Quien lo use llama a <see cref="ValidarFlujo"/>.</summary>
    public static Proyecto SinFlujo(string clave, string nombre, string? descripcion, Usuario lider)
    {
        ValidarClave(clave);
        lider.ExigirActivo("El líder del proyecto");
        return new Proyecto
        {
            Clave = clave,
            Nombre = Validar.Longitud(nombre, 1, MaximoNombre, "El nombre del proyecto debe tener de 1 a 100 caracteres."),
            Descripcion = Validar.Longitud(descripcion, 0, MaximoDescripcion, "La descripción del proyecto admite hasta 2.000 caracteres."),
            LiderId = lider.Id,
        };
    }

    public static void ValidarClave(string? clave)
    {
        if (clave is null || !FormatoClave.IsMatch(clave))
        {
            throw new ErrorDominio("La clave del proyecto debe tener de 2 a 10 letras mayúsculas (A-Z), sin números ni espacios.");
        }
    }

    /// <summary>Regla R7.</summary>
    public void AsegurarActivo()
    {
        if (Archivado) throw new ErrorDominio($"El proyecto {Clave} está archivado: solo se puede consultar.");
    }

    public void Archivar() => Archivado = true;

    /// <summary>Regla R8: un número entregado no se vuelve a usar.</summary>
    public int TomarNumero()
    {
        AsegurarActivo();
        return SiguienteNumero++;
    }

    public Estado EstadoInicial() => Estados.Single(e => e.EsInicial);

    public Estado EstadoPorId(int id) =>
        Estados.FirstOrDefault(e => e.Id == id)
        ?? throw new NoEncontrado($"No existe ese estado en el proyecto {Clave}.");

    public Estado EstadoPorNombre(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) throw new ErrorDominio("Indica el nombre del estado.");
        return Estados.FirstOrDefault(e => MismoNombre(e.Nombre, nombre))
            ?? throw new NoEncontrado($"No existe el estado «{nombre}» en el proyecto {Clave}.");
    }

    public Estado AgregarEstado(string nombre, CategoriaEstado categoria)
    {
        AsegurarActivo();
        var estado = new Estado
        {
            ProyectoId = Id,
            Nombre = ValidarNombreEstado(nombre, null),
            Categoria = categoria,
            Orden = Estados.Count == 0 ? 1 : Estados.Max(e => e.Orden) + 1,
        };
        Estados.Add(estado);
        return estado;
    }

    public void ActualizarEstado(int estadoId, string nombre, CategoriaEstado categoria, int orden, bool tieneTickets)
    {
        AsegurarActivo();
        var estado = EstadoPorId(estadoId);
        var nuevoNombre = ValidarNombreEstado(nombre, estado);
        ValidarCambioCategoria(estado, categoria, tieneTickets);
        ValidarPosicion(orden);

        estado.Nombre = nuevoNombre;
        estado.Categoria = categoria;
        Reubicar(estado, orden);
    }

    public void EliminarEstado(int estadoId, bool tieneTickets)
    {
        AsegurarActivo();
        var estado = EstadoPorId(estadoId);
        ValidarEliminacion(estado, tieneTickets);

        Transiciones.RemoveAll(t => t.SaleDe(estado) || t.LlegaA(estado));
        Estados.Remove(estado);
        Renumerar(Estados.OrderBy(e => e.Orden).ToList());
    }

    public Transicion AgregarTransicion(string nombre, string origen, string destino)
    {
        AsegurarActivo();
        var limpio = Validar.Longitud(nombre, 1, MaximoNombreFlujo, "El nombre de la transición debe tener de 1 a 50 caracteres.");
        var desde = EstadoPorNombre(origen);
        var hasta = EstadoPorNombre(destino);
        ValidarUnion(desde, hasta);

        var transicion = new Transicion
        {
            ProyectoId = Id,
            Nombre = limpio,
            EstadoOrigen = desde,
            EstadoOrigenId = desde.Id,
            EstadoDestino = hasta,
            EstadoDestinoId = hasta.Id,
        };
        Transiciones.Add(transicion);
        return transicion;
    }

    public void EliminarTransicion(int transicionId)
    {
        AsegurarActivo();
        var transicion = Transiciones.FirstOrDefault(t => t.Id == transicionId)
            ?? throw new NoEncontrado($"No existe esa transición en el proyecto {Clave}.");
        Transiciones.Remove(transicion);
    }

    /// <summary>Regla R3.</summary>
    public void ValidarFlujo()
    {
        var iniciales = Estados.Where(e => e.EsInicial).ToList();
        if (iniciales.Count != 1) throw new ErrorDominio("El flujo debe tener exactamente un estado inicial.");
        if (iniciales[0].Categoria != CategoriaEstado.PorHacer)
        {
            throw new ErrorDominio("El estado inicial debe ser de categoría Por hacer.");
        }

        if (!Estados.Any(e => e.Categoria == CategoriaEstado.Hecho))
        {
            throw new ErrorDominio("El flujo debe tener al menos un estado de categoría Hecho.");
        }
    }

    private string ValidarNombreEstado(string? nombre, Estado? propio)
    {
        var limpio = Validar.Longitud(nombre, 1, MaximoNombreFlujo, "El nombre del estado debe tener de 1 a 50 caracteres.");
        if (Estados.Any(e => e != propio && MismoNombre(e.Nombre, limpio)))
        {
            throw new ErrorDominio($"Ya existe un estado «{limpio}» en el proyecto. Usa otro nombre.");
        }

        return limpio;
    }

    private void ValidarCambioCategoria(Estado estado, CategoriaEstado categoria, bool tieneTickets)
    {
        if (estado.Categoria == categoria) return;
        if (tieneTickets)
        {
            throw new ErrorDominio($"No se puede cambiar la categoría de «{estado.Nombre}» porque tiene tickets. Muévelos a otro estado primero.");
        }

        if (estado.EsInicial) throw new ErrorDominio("El estado inicial debe ser de categoría Por hacer.");
        if (EsElUnicoHecho(estado))
        {
            throw new ErrorDominio("El flujo debe tener al menos un estado de categoría Hecho. Agrega otro antes de cambiar este.");
        }
    }

    private void ValidarEliminacion(Estado estado, bool tieneTickets)
    {
        if (estado.EsInicial) throw new ErrorDominio($"No se puede eliminar «{estado.Nombre}» porque es el estado inicial.");
        if (EsElUnicoHecho(estado))
        {
            throw new ErrorDominio($"No se puede eliminar «{estado.Nombre}» porque es el único estado de categoría Hecho. Agrega otro antes.");
        }

        if (tieneTickets)
        {
            throw new ErrorDominio($"No se puede eliminar «{estado.Nombre}» porque tiene tickets. Muévelos a otro estado primero.");
        }
    }

    private void ValidarUnion(Estado desde, Estado hasta)
    {
        if (desde == hasta) throw new ErrorDominio("Una transición debe unir dos estados distintos.");
        if (Transiciones.Any(t => t.SaleDe(desde) && t.LlegaA(hasta)))
        {
            throw new ErrorDominio($"Ya existe una transición de «{desde.Nombre}» a «{hasta.Nombre}».");
        }
    }

    private void ValidarPosicion(int orden)
    {
        if (orden < 1 || orden > Estados.Count)
        {
            throw new ErrorDominio($"El orden debe estar entre 1 y {Estados.Count}.");
        }
    }

    private bool EsElUnicoHecho(Estado estado) =>
        estado.Categoria == CategoriaEstado.Hecho && Estados.Count(e => e.Categoria == CategoriaEstado.Hecho) == 1;

    private void Reubicar(Estado estado, int posicion)
    {
        var ordenados = Estados.Where(e => e != estado).OrderBy(e => e.Orden).ToList();
        ordenados.Insert(posicion - 1, estado);
        Renumerar(ordenados);
    }

    private static void Renumerar(IReadOnlyList<Estado> estados)
    {
        for (var i = 0; i < estados.Count; i++) estados[i].Orden = i + 1;
    }

    private static bool MismoNombre(string actual, string buscado) =>
        string.Equals(actual, buscado.Trim(), StringComparison.OrdinalIgnoreCase);
}
