using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.Logging.Abstractions;
using Viamatica.Tickets.Dominio.Entidades;

namespace Viamatica.Tickets.Api.Datos;

public class TicketsDbContext(DbContextOptions<TicketsDbContext> options) : DbContext(options)
{
    private const string SinPermiso = "42501";
    private const string TablaInexistentePostgres = "42P01";
    private const string MensajeSinPermiso =
        "Las tablas de tickets no existen y este usuario no puede crearlas. Pide a quien facilita que arranque la API primero.";

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<TokenAcceso> Tokens => Set<TokenAcceso>();
    public DbSet<Proyecto> Proyectos => Set<Proyecto>();
    public DbSet<Estado> Estados => Set<Estado>();
    public DbSet<Transicion> Transiciones => Set<Transicion>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Comentario> Comentarios => Set<Comentario>();
    public DbSet<CambioTicket> Historial => Set<CambioTicket>();
    public DbSet<EtiquetaTicket> Etiquetas => Set<EtiquetaTicket>();

    /// <summary>El único lugar que nombra proveedores.</summary>
    public static void Configurar(DbContextOptionsBuilder opciones, IConfiguration configuracion)
    {
        var proveedor = configuracion["BaseDeDatos:Proveedor"] ?? "Sqlite";
        var nombre = configuracion["BaseDeDatos:Conexion"] ?? proveedor;
        var cadena = configuracion.GetConnectionString(nombre)
            ?? throw new InvalidOperationException($"Falta la cadena de conexión «{nombre}» en ConnectionStrings.");

        _ = proveedor.ToLowerInvariant() switch
        {
            "sqlite" => opciones.UseSqlite(cadena),
            "sqlserver" => opciones.UseSqlServer(cadena),
            "postgresql" => opciones.UseNpgsql(cadena),
            _ => throw new InvalidOperationException(
                $"BaseDeDatos:Proveedor «{proveedor}» no es válido. Usa Sqlite, SqlServer o PostgreSql."),
        };
    }

    /// <summary>Crea solo las tablas que faltan, aunque la base ya tenga otras. Nunca borra nada.</summary>
    public async Task CrearEsquemaAsync()
    {
        var creador = this.GetService<IRelationalDatabaseCreator>();
        if (!await creador.ExistsAsync()) await creador.CreateAsync();

        var faltantes = await TablasFaltantesAsync();
        if (faltantes.Count == 0) return;

        try
        {
            await CrearTablasAsync(faltantes);
        }
        catch (DbException error) when (error.SqlState == SinPermiso)
        {
            throw new InvalidOperationException(MensajeSinPermiso, error);
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configuracion)
    {
        configuracion.Properties<DateTime>().HaveConversion<FechaUtc>();
        configuracion.Properties<Enum>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        ConfigurarUsuarios(modelo.Entity<Usuario>());
        ConfigurarTokens(modelo.Entity<TokenAcceso>());
        ConfigurarProyectos(modelo.Entity<Proyecto>());
        ConfigurarEstados(modelo.Entity<Estado>());
        ConfigurarTransiciones(modelo.Entity<Transicion>());
        ConfigurarTickets(modelo.Entity<Ticket>());
        ConfigurarComentarios(modelo.Entity<Comentario>());
        ConfigurarHistorial(modelo.Entity<CambioTicket>());
        ConfigurarEtiquetas(modelo.Entity<EtiquetaTicket>());
    }

    private async Task<HashSet<string>> TablasFaltantesAsync()
    {
        // Preguntar por una tabla que falta produce un error esperado: este contexto no lo registra,
        // para que el arranque no se llene de errores falsos y el resto de la aplicación sí registre.
        var opciones = (DbContextOptions<TicketsDbContext>)this.GetService<IDbContextOptions>();
        await using var sonda = new TicketsDbContext(
            new DbContextOptionsBuilder<TicketsDbContext>(opciones).UseLoggerFactory(NullLoggerFactory.Instance).Options);

        IQueryable<object>[] consultas =
            [sonda.Usuarios, sonda.Tokens, sonda.Proyectos, sonda.Estados, sonda.Transiciones,
                sonda.Tickets, sonda.Comentarios, sonda.Historial, sonda.Etiquetas];
        var faltantes = new HashSet<string>();

        foreach (var consulta in consultas)
        {
            try
            {
                await consulta.AnyAsync();
            }
            // PostgreSQL dice qué pasó; los otros motores no informan SqlState y, si el fallo
            // fuera otro, la creación de la tabla lo vuelve a producir y ahí se propaga.
            catch (DbException error) when (error.SqlState is null or TablaInexistentePostgres)
            {
                faltantes.Add(Model.FindEntityType(consulta.ElementType)!.GetTableName()!);
            }
        }

        return faltantes;
    }

    private async Task CrearTablasAsync(IReadOnlySet<string> faltantes)
    {
        var modelo = this.GetService<IDesignTimeModel>().Model;
        var operaciones = this.GetService<IMigrationsModelDiffer>()
            .GetDifferences(null, modelo.GetRelationalModel())
            .Where(o => o is CreateTableOperation tabla && faltantes.Contains(tabla.Name)
                || o is CreateIndexOperation indice && faltantes.Contains(indice.Table))
            .ToList();
        var comandos = this.GetService<IMigrationsSqlGenerator>().Generate(operaciones, modelo);

        await this.GetService<IMigrationCommandExecutor>()
            .ExecuteNonQueryAsync(comandos, this.GetService<IRelationalConnection>());
    }

    private static void ConfigurarUsuarios(EntityTypeBuilder<Usuario> usuario)
    {
        usuario.ToTable("tk_usuarios");
        usuario.Property(u => u.Alias).HasMaxLength(50);
        usuario.Property(u => u.Nombre).HasMaxLength(100);
        usuario.Property(u => u.Correo).HasMaxLength(200);
        usuario.Property(u => u.HashClave).HasMaxLength(200);
        usuario.HasIndex(u => u.Alias).IsUnique();
    }

    private static void ConfigurarTokens(EntityTypeBuilder<TokenAcceso> token)
    {
        token.ToTable("tk_tokens");
        token.Property(t => t.Nombre).HasMaxLength(TokenAcceso.MaximoNombre);
        token.Property(t => t.Hash).HasMaxLength(64);
        token.Property(t => t.Prefijo).HasMaxLength(8);
        token.HasIndex(t => t.Hash).IsUnique();
        token.HasIndex(t => t.UsuarioId);
        token.HasOne<Usuario>().WithMany().HasForeignKey(t => t.UsuarioId).OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigurarProyectos(EntityTypeBuilder<Proyecto> proyecto)
    {
        proyecto.ToTable("tk_proyectos");
        proyecto.Property(p => p.Clave).HasMaxLength(10);
        proyecto.Property(p => p.Nombre).HasMaxLength(Proyecto.MaximoNombre);
        proyecto.Property(p => p.Descripcion).HasMaxLength(Proyecto.MaximoDescripcion);
        // Dos APIs sobre la misma base no pueden entregar el mismo número de ticket.
        proyecto.Property(p => p.SiguienteNumero).IsConcurrencyToken();
        proyecto.HasIndex(p => p.Clave).IsUnique();
        proyecto.HasOne<Usuario>().WithMany().HasForeignKey(p => p.LiderId).OnDelete(DeleteBehavior.Restrict);
        proyecto.HasMany(p => p.Estados).WithOne().HasForeignKey(e => e.ProyectoId).OnDelete(DeleteBehavior.Cascade);
        proyecto.HasMany(p => p.Transiciones).WithOne().HasForeignKey(t => t.ProyectoId).OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigurarEstados(EntityTypeBuilder<Estado> estado)
    {
        estado.ToTable("tk_estados");
        estado.Property(e => e.Nombre).HasMaxLength(Proyecto.MaximoNombreFlujo);
        estado.HasIndex(e => new { e.ProyectoId, e.Nombre }).IsUnique();
    }

    private static void ConfigurarTransiciones(EntityTypeBuilder<Transicion> transicion)
    {
        transicion.ToTable("tk_transiciones");
        transicion.Property(t => t.Nombre).HasMaxLength(Proyecto.MaximoNombreFlujo);
        // ClientCascade: SQL Server no admite dos caminos de borrado en cascada desde el proyecto.
        transicion.HasOne(t => t.EstadoOrigen).WithMany()
            .HasForeignKey(t => t.EstadoOrigenId).OnDelete(DeleteBehavior.ClientCascade);
        transicion.HasOne(t => t.EstadoDestino).WithMany()
            .HasForeignKey(t => t.EstadoDestinoId).OnDelete(DeleteBehavior.ClientCascade);
    }

    private static void ConfigurarTickets(EntityTypeBuilder<Ticket> ticket)
    {
        ticket.ToTable("tk_tickets");
        ticket.Property(t => t.Clave).HasMaxLength(25);
        ticket.Property(t => t.Titulo).HasMaxLength(Ticket.MaximoTitulo);
        ticket.Property(t => t.Descripcion).HasMaxLength(Ticket.MaximoDescripcion);
        ticket.Property(t => t.Resolucion).HasMaxLength(Ticket.MaximoNota);
        ticket.Property(t => t.CommitSolucion).HasMaxLength(40);
        // Todo cambio mueve esta fecha: si dos escrituras parten del mismo ticket, solo entra la primera.
        ticket.Property(t => t.ActualizadoEl).IsConcurrencyToken();
        ticket.HasIndex(t => t.Clave).IsUnique();
        ticket.HasOne<Proyecto>().WithMany().HasForeignKey(t => t.ProyectoId).OnDelete(DeleteBehavior.Restrict);
        ticket.HasOne<Estado>().WithMany().HasForeignKey(t => t.EstadoId).OnDelete(DeleteBehavior.Restrict);
        ticket.HasOne<Usuario>().WithMany().HasForeignKey(t => t.InformanteId).OnDelete(DeleteBehavior.Restrict);
        ticket.HasOne<Usuario>().WithMany().HasForeignKey(t => t.ResponsableId).OnDelete(DeleteBehavior.Restrict);
        ticket.HasMany(t => t.Comentarios).WithOne().HasForeignKey(c => c.TicketId).OnDelete(DeleteBehavior.Cascade);
        ticket.HasMany(t => t.Historial).WithOne().HasForeignKey(c => c.TicketId).OnDelete(DeleteBehavior.Cascade);
        ticket.HasMany(t => t.Etiquetas).WithOne().HasForeignKey(e => e.TicketId).OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigurarComentarios(EntityTypeBuilder<Comentario> comentario)
    {
        comentario.ToTable("tk_comentarios");
        comentario.Property(c => c.Texto).HasMaxLength(Ticket.MaximoNota);
        comentario.Property(c => c.Via).HasMaxLength(TokenAcceso.MaximoNombre);
        comentario.HasOne<Usuario>().WithMany().HasForeignKey(c => c.AutorId).OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigurarHistorial(EntityTypeBuilder<CambioTicket> cambio)
    {
        cambio.ToTable("tk_historial");
        cambio.Property(c => c.Campo).HasMaxLength(30);
        cambio.Property(c => c.Via).HasMaxLength(TokenAcceso.MaximoNombre);
        cambio.HasOne<Usuario>().WithMany().HasForeignKey(c => c.AutorId).OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigurarEtiquetas(EntityTypeBuilder<EtiquetaTicket> etiqueta)
    {
        etiqueta.ToTable("tk_etiquetas");
        etiqueta.HasKey(e => new { e.TicketId, e.Nombre });
        etiqueta.Property(e => e.Nombre).HasMaxLength(Ticket.MaximoEtiqueta);
    }

    /// <summary>SQLite y SQL Server no guardan la zona: al leer, las fechas se marcan como UTC.</summary>
    private sealed class FechaUtc() : ValueConverter<DateTime, DateTime>(
        fecha => fecha,
        fecha => DateTime.SpecifyKind(fecha, DateTimeKind.Utc));
}
