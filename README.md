# VIAMATICA Tickets

Gestor de tickets inspirado en Jira, hecho con .NET 10: API con Minimal API y EF Core, y web con Blazor Server. Sirve como sistema de tickets de ejemplo para conectarlo con Claude por MCP.

## Qué hace y qué no hace

Maneja proyectos, un flujo de estados por proyecto, tickets, comentarios, historial, etiquetas y un tablero Kanban.

No hace lo siguiente:

- **No tiene inicio de sesión.** Las lecturas son abiertas. En las escrituras, la web elige con qué usuario actuar y las integraciones se identifican con una clave de API. Con la configuración por defecto, quien pueda llegar a la API puede escribir a nombre de cualquier usuario: es una comodidad de demostración.
- **No envía correos ni adjunta archivos.**
- No incluye sprints, backlog ni el servidor MCP.

## Requisitos

- SDK de .NET 10 (`dotnet --version`).
- PowerShell.
- Git.
- Acceso a NuGet para restaurar los paquetes.
- Con SQLite, el motor por defecto, no hay que instalar nada más. PostgreSQL y SQL Server necesitan un servidor disponible.
- Solo para trabajar en el código con Claude Code: Git Bash, porque los hooks de `.claude/hooks` se ejecutan con `bash`.

## Cómo ejecutar

Todos los comandos se ejecutan en PowerShell desde la raíz del repositorio.

### API

```powershell
dotnet run --project src/Viamatica.Tickets.Api
```

Queda en http://localhost:5180. Las rutas cuelgan de `/api` (por ejemplo, http://localhost:5180/api/proyectos) y la descripción OpenAPI está en http://localhost:5180/openapi/v1.json. El contrato completo está en `docs/api.md`.

En el primer arranque crea la base SQLite `src/Viamatica.Tickets.Api/tickets.db` y carga los datos de ejemplo.

### Web

La web requiere la API en marcha. En otra terminal:

```powershell
dotnet run --project src/Viamatica.Tickets.Web
```

Queda en http://localhost:5190.

### Otro puerto

Para cambiar el puerto de la API, indica la nueva dirección a las dos aplicaciones:

```powershell
dotnet run --project src/Viamatica.Tickets.Api -- --urls http://localhost:5181
dotnet run --project src/Viamatica.Tickets.Web -- --Api:UrlBase http://localhost:5181
```

El puerto de la web se cambia igual, con `-- --urls`.

### Pruebas

```powershell
dotnet test
dotnet test --filter "FullyQualifiedName~TicketPruebas"   # una clase o prueba
```

Las pruebas usan repositorios en memoria: no necesitan base de datos ni la API en marcha.

## Cómo elegir el motor de base de datos

| Clave de configuración | Para qué sirve |
|---|---|
| `BaseDeDatos:Proveedor` | Motor: `Sqlite` (por defecto), `SqlServer` o `PostgreSql`. |
| `BaseDeDatos:Conexion` | Opcional. Nombre de la cadena de `ConnectionStrings` que se usa. Si falta, se usa la que se llama igual que el proveedor. |
| `ConnectionStrings:<nombre>` | Cadena de conexión. |

`src/Viamatica.Tickets.Api/appsettings.json` trae las cadenas `Sqlite`, `PostgreSql` y `SqlServer` de ejemplo, sin credenciales. **Las cadenas con contraseña van en user-secrets, nunca en `appsettings.json`.** Un valor de user-secrets tiene prioridad sobre el de `appsettings.json`.

`dotnet run` arranca la API en el entorno `Development`, que es donde .NET lee user-secrets. En otro entorno, usa variables de entorno (por ejemplo, `ConnectionStrings__PostgreSql`).

Para tener varias conexiones guardadas, dale a cada una un nombre y elige cuál usar con `BaseDeDatos:Conexion`. El proveedor debe corresponder al motor de esa cadena:

```powershell
dotnet user-secrets set "ConnectionStrings:<nombre>" '<cadena-de-conexión>' --project src/Viamatica.Tickets.Api
dotnet user-secrets set "BaseDeDatos:Conexion" "<nombre>" --project src/Viamatica.Tickets.Api
```

Al arrancar, la API crea las tablas `tk_*` que falten, aunque la base ya tenga otras tablas. No usa migraciones: nunca borra ni modifica una tabla existente, así que un cambio de columnas hay que aplicarlo aparte.

## PostgreSQL con el esquema compartido `tickets`

Varias personas usan el mismo esquema `tickets` y comparten el tablero. Cada una entra con su propio usuario de la base.

| Usuario | Qué puede hacer en `tickets` |
|---|---|
| `facilitador` | Crear y alterar tablas, y leer y escribir filas. |
| Alumnos (rol de grupo `tickets_app`) | Leer, insertar, editar y borrar filas. No crean, alteran ni borran tablas. |

### 1. Preparar el esquema (una sola vez)

`scripts/supabase-esquema-tickets.sql` crea el esquema y los permisos. Se ejecuta como `postgres` y requiere que ya existan los roles `facilitador` y `alumnoNN`. En la base del taller ya está aplicado: no hace falta volver a ejecutarlo.

### 2. Inicializar con `facilitador`

Solo `facilitador` puede crear las tablas, así que arranca la API antes que los demás:

```powershell
dotnet user-secrets set "BaseDeDatos:Proveedor" "PostgreSql" --project src/Viamatica.Tickets.Api
dotnet user-secrets set "ConnectionStrings:PostgreSql" 'Host=<host-del-pooler>;Port=5432;Database=postgres;Username=facilitador.<id-del-proyecto>;Password=<tu-contraseña>;SSL Mode=Require;Search Path=tickets;Maximum Pool Size=1' --project src/Viamatica.Tickets.Api
dotnet run --project src/Viamatica.Tickets.Api
```

La API crea las tablas y carga las semillas. Comprueba en http://localhost:5180/api/proyectos que aparece el proyecto de ejemplo.

Las comillas simples evitan que PowerShell interprete los caracteres `$` que pueda tener la contraseña.

### 3. Cada alumno

```powershell
dotnet user-secrets set "BaseDeDatos:Proveedor" "PostgreSql" --project src/Viamatica.Tickets.Api
dotnet user-secrets set "ConnectionStrings:PostgreSql" 'Host=<host-del-pooler>;Port=5432;Database=postgres;Username=alumnoNN.<id-del-proyecto>;Password=<tu-contraseña>;SSL Mode=Require;Search Path=tickets;Maximum Pool Size=1' --project src/Viamatica.Tickets.Api
```

- `Search Path=tickets` es obligatorio: sin él, la API buscaría las tablas en otro esquema.
- `Maximum Pool Size=1` es obligatorio en la base del taller, porque cada usuario tiene un límite de conexiones.
- Si un alumno arranca antes de que `facilitador` haya creado las tablas, la API se detiene con el mensaje «Las tablas de tickets no existen y este usuario no puede crearlas. Pide a quien facilita que arranque la API primero.»

### Volver a SQLite

```powershell
dotnet user-secrets remove "BaseDeDatos:Proveedor" --project src/Viamatica.Tickets.Api
```

Si definiste `BaseDeDatos:Conexion`, quítala también.

### Volver a empezar con los datos de ejemplo

Sigue la sección «Vaciar los datos» al final de `scripts/supabase-esquema-tickets.sql`, como `postgres`, y repite el paso 2. **Borra los datos de todas las personas que comparten el esquema.**

El detalle para el taller está en la sección 5 de `plan/00-instrucciones-consola.md`.

## SQL Server

Guarda el proveedor y la cadena en user-secrets:

```powershell
dotnet user-secrets set "BaseDeDatos:Proveedor" "SqlServer" --project src/Viamatica.Tickets.Api
dotnet user-secrets set "ConnectionStrings:SqlServer" 'Server=<servidor>;Database=Tickets;User Id=<usuario>;Password=<tu-contraseña>;TrustServerCertificate=True' --project src/Viamatica.Tickets.Api
dotnet run --project src/Viamatica.Tickets.Api
```

Con un SQL Server local y autenticación de Windows basta con cambiar el proveedor: la cadena `SqlServer` de `appsettings.json` ya apunta a `localhost`.

Si la base no existe, la API intenta crearla, y para eso el usuario necesita permiso. `TrustServerCertificate=True` acepta el certificado del servidor sin validarlo: úsalo solo en desarrollo.

## Cómo identificar quién actúa

Toda escritura necesita una de estas dos cabeceras. Sin un usuario válido, la API responde 401. Si llegan las dos, manda `X-Api-Key`, aunque la clave no sirva.

| Cabecera | Quién la usa | Valor |
|---|---|---|
| `X-Api-Key` | Integraciones, como un servidor MCP | Una clave configurada en `Integraciones:Claves`. |
| `X-Usuario` | La web | El alias de un usuario activo. |

### Crear una clave de API

Cada clave se guarda en `Integraciones:Claves:<alias>`, donde `<alias>` es un usuario **activo** de tipo **Integracion**. Los datos de ejemplo traen uno: `claude`.

```powershell
dotnet user-secrets set "Integraciones:Claves:claude" "<clave-larga-y-aleatoria>" --project src/Viamatica.Tickets.Api
```

La integración envía la clave en la cabecera `X-Api-Key`, y sus cambios aparecen en el historial a nombre de ese usuario:

```powershell
$cabeceras = @{ 'X-Api-Key' = '<tu-clave-de-api>' }
$cuerpo = @{ texto = 'Comentario de prueba' } | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri 'http://localhost:5180/api/tickets/<clave-del-ticket>/comentarios' -Headers $cabeceras -ContentType 'application/json' -Body $cuerpo
```

### `X-Usuario` y `Acceso:PermitirCabeceraUsuario`

`X-Usuario` no pide ninguna prueba de identidad. La API la acepta solo si `Acceso:PermitirCabeceraUsuario` es `true`, que es el valor de `appsettings.json`. En una instalación compartida conviene ponerlo en `false`: entonces solo se puede escribir con una clave de API, y la web, que usa `X-Usuario`, queda sin poder escribir.

## Datos de ejemplo

La carpeta `data/` tiene usuarios ficticios y un proyecto de ejemplo con 28 tickets (`usuarios.json`, `proyectos.json` y `tickets.json`).

La API los carga al arrancar **solo si no hay ningún proyecto** en la base. La carpeta se indica en `Semilla:Ruta` (por defecto `../../data`, relativa a la carpeta del proyecto de la API); si queda vacía, no se carga nada. Si una semilla no es válida, la API se detiene y dice qué archivo y registro fallaron.

### Resembrar SQLite

Detén la API, borra la base y vuelve a arrancar. Se pierde todo lo que hayas cambiado.

```powershell
Remove-Item src/Viamatica.Tickets.Api/tickets.db*
dotnet run --project src/Viamatica.Tickets.Api
```

El asterisco incluye los archivos auxiliares que SQLite puede dejar junto a `tickets.db`.

## Limitaciones conocidas

- La búsqueda por texto no distingue mayúsculas, pero sí tildes. En SQLite, además, una mayúscula con tilde no iguala a su minúscula.
- La API todavía no se ha probado contra PostgreSQL ni contra SQL Server.

## Qué hay en el repositorio

| Ruta | Contenido |
|---|---|
| `src/Viamatica.Tickets.Dominio` | Entidades, reglas de negocio, puertos, servicios y DTO compartidos. |
| `src/Viamatica.Tickets.Api` | Minimal API y adaptadores de EF Core. |
| `src/Viamatica.Tickets.Web` | Web en Blazor Server. |
| `tests/Viamatica.Tickets.Pruebas` | Pruebas con xUnit sobre el Dominio. |
| `data/` | Semillas: usuarios ficticios y un proyecto de ejemplo. |
| `docs/modelo-de-dominio.md` | Entidades, reglas de negocio y evaluación frente a Jira. |
| `docs/api.md` | Contrato HTTP y cómo se identifica quien actúa. |
| `scripts/` | Script del esquema compartido en PostgreSQL. |
| `plan/` | Instrucciones de consola y encargo de construcción por fases. |
| `CLAUDE.md` y `src/*/CLAUDE.md` | Instrucciones para Claude Code: generales, del Dominio, de la API y de la web. |
| `.claude/rules/` | Reglas por ruta: backend y SOLID, base de datos, pruebas y estilos. |
| `.claude/hooks/` | Hooks guardianes que bloquean comandos destructivos y el push a `main`. |
| `.claude/agents/` y `.claude/skills/` | Subagente `revisor-calidad` y skill `/verificar`. |

## Arquitectura en una línea

Hexagonal: `Web → Dominio ← Api`. El Dominio define las reglas y los puertos; la API los implementa con EF Core y publica las rutas; la web habla con la API solo por HTTP.

La construcción por fases con Claude Code se explica en `plan/00-instrucciones-consola.md`.
