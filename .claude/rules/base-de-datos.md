---
paths:
  - "src/Viamatica.Tickets.Api/Datos/**"
  - "src/Viamatica.Tickets.Api/appsettings*.json"
  - "scripts/**/*.sql"
---
# Base de datos

- Cada repositorio de `Datos/` implementa un puerto del Dominio (`RepositorioTicketsEf : IRepositorioTickets`; el sufijo `Ef` nombra la tecnología del adaptador).
- `TicketsDbContext` solo se usa dentro de `Datos/`; fuera de ahí se inyecta el puerto.
- El motor se elige con `BaseDeDatos:Proveedor` (`Sqlite`, `SqlServer`, `PostgreSql`) y la cadena de `ConnectionStrings` del mismo nombre, salvo que `BaseDeDatos:Conexion` indique otro nombre. Solo `TicketsDbContext.Configurar` nombra proveedores.
- El código de `Datos/` funciona igual en los tres motores: sin SQL crudo ni funciones propias de un motor. Si una consulta lo necesita, pregunta antes.
- Todas las tablas llevan el prefijo `tk_` (`tk_tickets`, `tk_proyectos`), para convivir con otras tablas en el mismo esquema.
- En PostgreSQL el esquema lo fija la cadena de conexión con `Search Path`; el código no nombra esquemas. Varias personas comparten el esquema `tickets`: solo `facilitador` crea tablas y el resto lee y escribe filas. Un cambio de esquema (tabla o columna nueva) lo aplica quien facilita.
- El esquema lo crea `TicketsDbContext.CrearEsquema` al arrancar y nunca borra tablas ni datos: solo crea las tablas que faltan y deja pasar cualquier otro error.
- Las lecturas usan `AsNoTracking`. Para guardar, modifica entidades con tracking y llama a `SaveChangesAsync` una vez por operación.
- Una consulta de lista nunca carga comentarios ni historial; esos se cargan solo en el detalle del ticket.
- Las fechas se guardan en UTC: `DateTime.UtcNow`, o `DateTime.SpecifyKind(..., DateTimeKind.Utc)` al leer las semillas.
- `appsettings.json` no lleva contraseñas ni claves de API: van en user-secrets.
