using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Viamatica.Tickets.Dominio.Entidades;
using Viamatica.Tickets.Dominio.Errores;

namespace Viamatica.Tickets.Api.Datos;

/// <summary>Carga data/ en el primer arranque, solo si no hay proyectos.</summary>
public class Sembrador(
    TicketsDbContext db, IConfiguration configuracion, IHostEnvironment entorno, ILogger<Sembrador> log)
{
    private static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    public async Task SembrarAsync()
    {
        var ruta = configuracion["Semilla:Ruta"];
        if (string.IsNullOrWhiteSpace(ruta) || await db.Proyectos.AnyAsync()) return;

        var carpeta = Path.GetFullPath(ruta, entorno.ContentRootPath);
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var usuarios = await SembrarUsuariosAsync(carpeta);
        var proyectos = await SembrarProyectosAsync(carpeta, usuarios);
        var tickets = await SembrarTicketsAsync(carpeta, usuarios, proyectos);
        await transaccion.CommitAsync();

        log.LogInformation(
            "Semillas cargadas: {Usuarios} usuarios, {Proyectos} proyectos y {Tickets} tickets.",
            usuarios.Count, proyectos.Count, tickets);
    }

    private async Task<Dictionary<string, Usuario>> SembrarUsuariosAsync(string carpeta)
    {
        var usuarios = new Dictionary<string, Usuario>();
        foreach (var s in Leer<UsuarioSemilla>(carpeta, "usuarios.json"))
        {
            Intentar($"usuarios.json, usuario «{s.Alias}»", () =>
            {
                if (usuarios.ContainsKey(s.Alias)) throw new ErrorDominio("El alias está repetido.");
                usuarios[s.Alias] = Usuario.Crear(s.Alias, s.Nombre, s.Correo, s.Tipo, s.Activo);
            });
        }

        db.Usuarios.AddRange(usuarios.Values);
        await db.SaveChangesAsync();
        return usuarios;
    }

    private async Task<Dictionary<string, Proyecto>> SembrarProyectosAsync(
        string carpeta, Dictionary<string, Usuario> usuarios)
    {
        var proyectos = new Dictionary<string, Proyecto>();
        foreach (var s in Leer<ProyectoSemilla>(carpeta, "proyectos.json"))
        {
            Intentar($"proyectos.json, proyecto «{s.Clave}»", () =>
            {
                if (proyectos.ContainsKey(s.Clave)) throw new ErrorDominio("La clave está repetida.");
                proyectos[s.Clave] = ArmarProyecto(s, usuarios);
            });
        }

        db.Proyectos.AddRange(proyectos.Values);
        await db.SaveChangesAsync();
        return proyectos;
    }

    private static Proyecto ArmarProyecto(ProyectoSemilla s, Dictionary<string, Usuario> usuarios)
    {
        var proyecto = Proyecto.SinFlujo(s.Clave, s.Nombre, s.Descripcion, Buscar(usuarios, s.Lider));
        foreach (var e in s.Estados)
        {
            var estado = proyecto.AgregarEstado(e.Nombre, e.Categoria);
            estado.Orden = e.Orden;
            estado.EsInicial = e.EsInicial;
        }

        foreach (var t in s.Transiciones) proyecto.AgregarTransicion(t.Nombre, t.Origen, t.Destino);
        proyecto.ValidarFlujo();
        return proyecto;
    }

    private async Task<int> SembrarTicketsAsync(
        string carpeta, Dictionary<string, Usuario> usuarios, Dictionary<string, Proyecto> proyectos)
    {
        var claves = new HashSet<string>();
        var ordenes = new Dictionary<int, int>();
        // Por número, para que la posición en cada columna siga ese orden.
        foreach (var s in Leer<TicketSemilla>(carpeta, "tickets.json").OrderBy(t => t.Proyecto).ThenBy(t => t.Numero))
        {
            Intentar($"tickets.json, ticket {s.Proyecto}-{s.Numero}", () =>
            {
                if (!claves.Add($"{s.Proyecto}-{s.Numero}")) throw new ErrorDominio("El número está repetido.");
                db.Tickets.Add(ArmarTicket(s, usuarios, proyectos, ordenes));
            });
        }

        await db.SaveChangesAsync();
        return claves.Count;
    }

    private static Ticket ArmarTicket(
        TicketSemilla s,
        Dictionary<string, Usuario> usuarios,
        Dictionary<string, Proyecto> proyectos,
        Dictionary<int, int> ordenes)
    {
        var proyecto = proyectos.GetValueOrDefault(s.Proyecto)
            ?? throw new NoEncontrado($"No existe el proyecto {s.Proyecto}.");
        var estadoId = proyecto.EstadoPorNombre(s.Estado).Id;
        ordenes[estadoId] = ordenes.GetValueOrDefault(estadoId) + 1;

        var ticket = Ticket.Importar(proyecto, new TicketImportado(
            s.Numero, s.Tipo, s.Titulo, s.Descripcion, s.Prioridad, s.Estado,
            Buscar(usuarios, s.Informante),
            s.Responsable is null ? null : Buscar(usuarios, s.Responsable),
            s.Etiquetas, ordenes[estadoId], Utc(s.CreadoEl),
            s.ResueltoEl is { } resuelto ? Utc(resuelto) : null,
            s.Resolucion, s.Commit));

        foreach (var c in (s.Comentarios ?? []).OrderBy(c => c.Fecha))
        {
            var actualizado = ticket.ActualizadoEl;
            ticket.Comentar(proyecto, c.Texto, Buscar(usuarios, c.Autor), Utc(c.Fecha));
            if (actualizado > ticket.ActualizadoEl) ticket.ActualizadoEl = actualizado;
        }

        return ticket;
    }

    private static List<T> Leer<T>(string carpeta, string archivo)
    {
        var ruta = Path.Combine(carpeta, archivo);
        if (!File.Exists(ruta)) throw new InvalidOperationException($"No se encontró la semilla {ruta}.");

        try
        {
            return JsonSerializer.Deserialize<List<T>>(File.ReadAllText(ruta), Opciones) ?? [];
        }
        catch (JsonException error)
        {
            throw new InvalidOperationException($"Semilla no válida en {archivo}: {error.Message}", error);
        }
    }

    private static Usuario Buscar(Dictionary<string, Usuario> usuarios, string alias) =>
        usuarios.GetValueOrDefault(alias) ?? throw new NoEncontrado($"No existe el usuario «{alias}».");

    private static DateTime Utc(DateTime fecha) => fecha.Kind == DateTimeKind.Unspecified
        ? DateTime.SpecifyKind(fecha, DateTimeKind.Utc)
        : fecha.ToUniversalTime();

    private static void Intentar(string donde, Action accion)
    {
        try
        {
            accion();
        }
        catch (Exception error) when (error is ErrorDominio or NoEncontrado)
        {
            throw new InvalidOperationException($"Semilla no válida en {donde}: {error.Message}", error);
        }
    }
}
