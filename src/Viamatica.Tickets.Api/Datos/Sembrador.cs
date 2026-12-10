using Microsoft.EntityFrameworkCore;
using Viamatica.Tickets.Dominio.Entidades;
using Viamatica.Tickets.Dominio.Errores;
using Viamatica.Tickets.Dominio.Puertos;

namespace Viamatica.Tickets.Api.Datos;

/// <summary>
/// Carga data/ cuando no hay proyectos y, en cada arranque, lo nuevo de data/privado/.
/// Las claves iniciales nunca se guardan en claro ni se escriben en un log.
/// </summary>
public class Sembrador(
    TicketsDbContext db,
    SembradorTickets tickets,
    IProtectorClaves protector,
    IConfiguration configuracion,
    IHostEnvironment entorno,
    ILogger<Sembrador> log)
{
    public async Task SembrarAsync()
    {
        if (configuracion["Semilla:Ruta"] is { Length: > 0 } ruta)
        {
            var publica = Path.GetFullPath(ruta, entorno.ContentRootPath);
            // Todo o nada: si algo de las semillas no sirve, no queda nada a medias.
            await using var transaccion = await db.Database.BeginTransactionAsync();
            var nuevos = await db.Proyectos.AnyAsync() ? [] : await SembrarPublicoAsync(publica);
            await SembrarPrivadoAsync(CarpetaPrivada(publica), nuevos);
            await transaccion.CommitAsync();
        }

        await AvisarSiNadiePuedeIngresarAsync();
    }

    private string CarpetaPrivada(string publica) =>
        configuracion["Semilla:RutaPrivada"] is { Length: > 0 } ruta
            ? Path.GetFullPath(ruta, entorno.ContentRootPath)
            : Path.Combine(publica, "privado");

    /// <summary>Devuelve los alias creados.</summary>
    private async Task<HashSet<string>> SembrarPublicoAsync(string carpeta)
    {
        var usuarios = await SembrarUsuariosAsync(
            LectorSemillas.Leer<UsuarioSemilla>(carpeta, "usuarios.json"), "usuarios.json");
        await SembrarProyectosAsync(carpeta);
        var cargados = await tickets.SembrarAsync(
            LectorSemillas.Leer<TicketSemilla>(carpeta, "tickets.json"), "tickets.json");

        log.LogInformation("Semillas cargadas: {Usuarios} usuarios y {Tickets} tickets.", usuarios.Count, cargados);
        return usuarios;
    }

    /// <summary>Los tickets solo se crean para quien se creó en este arranque: así no se repiten.</summary>
    private async Task SembrarPrivadoAsync(string carpeta, HashSet<string> nuevos)
    {
        if (!Directory.Exists(carpeta)) return;

        var creados = await SembrarUsuariosAsync(
            LectorSemillas.LeerSiExiste<UsuarioSemilla>(carpeta, "usuarios.json"), "privado/usuarios.json");
        nuevos.UnionWith(creados);
        var suyos = LectorSemillas.LeerSiExiste<TicketSemilla>(carpeta, "tickets.json")
            .Where(t => t.Responsable is not null && nuevos.Contains(t.Responsable))
            .ToList();
        var cargados = await tickets.SembrarAsync(suyos, "privado/tickets.json");

        if (creados.Count > 0 || cargados > 0)
        {
            log.LogInformation("Datos privados: {Usuarios} usuarios y {Tickets} tickets nuevos.", creados.Count, cargados);
        }
    }

    /// <summary>Crea solo los alias que no existen: a uno existente no se le toca ni la clave.</summary>
    private async Task<HashSet<string>> SembrarUsuariosAsync(List<UsuarioSemilla> semillas, string archivo)
    {
        var existentes = (await db.Usuarios.Select(u => u.Alias).ToListAsync()).ToHashSet();
        var vistos = new HashSet<string>();
        var creados = new HashSet<string>();
        foreach (var s in semillas)
        {
            LectorSemillas.Intentar($"{archivo}, usuario «{s.Alias}»", () =>
            {
                if (!vistos.Add(s.Alias)) throw new ErrorDominio("El alias está repetido.");
                if (existentes.Contains(s.Alias)) return;
                db.Usuarios.Add(ArmarUsuario(s));
                creados.Add(s.Alias);
            });
        }

        await db.SaveChangesAsync();
        return creados;
    }

    private Usuario ArmarUsuario(UsuarioSemilla s)
    {
        var usuario = Usuario.Crear(s.Alias, s.Nombre, s.Correo, s.EsAdministrador, s.Activo);
        if (s.ClaveInicial is not null)
        {
            usuario.AsignarClave(protector.Proteger(Usuario.ValidarClave(s.ClaveInicial)));
        }

        return usuario;
    }

    private async Task SembrarProyectosAsync(string carpeta)
    {
        var usuarios = await db.Usuarios.ToDictionaryAsync(u => u.Alias);
        var proyectos = new Dictionary<string, Proyecto>();
        foreach (var s in LectorSemillas.Leer<ProyectoSemilla>(carpeta, "proyectos.json"))
        {
            LectorSemillas.Intentar($"proyectos.json, proyecto «{s.Clave}»", () =>
            {
                if (proyectos.ContainsKey(s.Clave)) throw new ErrorDominio("La clave está repetida.");
                proyectos[s.Clave] = ArmarProyecto(s, usuarios);
            });
        }

        db.Proyectos.AddRange(proyectos.Values);
        await db.SaveChangesAsync();
    }

    private static Proyecto ArmarProyecto(ProyectoSemilla s, Dictionary<string, Usuario> usuarios)
    {
        var lider = LectorSemillas.Buscar(usuarios, s.Lider);
        var proyecto = Proyecto.SinFlujo(s.Clave, s.Nombre, s.Descripcion, lider);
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

    private async Task AvisarSiNadiePuedeIngresarAsync()
    {
        if (await db.Usuarios.AnyAsync(u => u.Activo && u.HashClave != "")) return;

        log.LogWarning(
            "Nadie puede ingresar todavía: copia data/privado.ejemplo/ como data/privado/, "
            + "cambia la clave inicial en usuarios.json y vuelve a arrancar la API.");
    }
}
