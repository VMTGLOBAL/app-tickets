# CLAUDE.md

Guía para Claude Code en este repositorio.

## Qué es
VIAMATICA Tickets: gestor de tickets inspirado en Jira, en .NET 10 (`Viamatica.Tickets.slnx`). Monorepositorio con API y web. Cada persona ingresa con su alias y su clave; las integraciones usan un token personal de una persona. Hay dos niveles: miembro y administrador. No envía correos ni adjunta archivos.

La aplicación es genérica. Ningún nombre de cliente va en el código; los proyectos y tickets de ejemplo viven solo en `data/`.

## Comandos (PowerShell, desde la raíz)
```powershell
dotnet run --project src/Viamatica.Tickets.Api    # API en http://localhost:5180
dotnet run --project src/Viamatica.Tickets.Web    # Web en http://localhost:5190 (requiere la API)
dotnet test
dotnet test --filter "FullyQualifiedName~TicketPruebas"   # una clase o prueba
```
Otro puerto: `-- --urls http://localhost:5181` en la API y `-- --Api:UrlBase http://localhost:5181` en la Web.
Resembrar SQLite: detén la API y borra `src/Viamatica.Tickets.Api/tickets.db`.
PostgreSQL y SQL Server: la cadena de conexión (con su contraseña) va en user-secrets (`dotnet user-secrets set ... --project src/Viamatica.Tickets.Api`), nunca en `appsettings.json`. Detalle en el README.
Para ingresar hace falta `data/privado/`: cópiala de `data/privado.ejemplo/`. No la leas, copies ni muestres.

## Mapa
- `src/Viamatica.Tickets.Dominio`: entidades, reglas de negocio, puertos, servicios de caso de uso y DTO compartidos (`Contratos.cs`).
- `src/Viamatica.Tickets.Api`: Minimal API (`Endpoints/`), registro de módulos (`Modulo*.cs`) y adaptadores de EF Core (`Datos/`).
- `src/Viamatica.Tickets.Web`: Blazor Server; habla con la API solo por HTTP.
- `src/Viamatica.Tickets.Mcp`: servidor MCP por stdio; habla con la API solo por HTTP.
- `tests/Viamatica.Tickets.Pruebas`: xUnit sobre el Dominio, con repositorios en memoria.
- `data/`: semillas JSON que la API carga en el primer arranque.
- `docs/modelo-de-dominio.md` y `docs/api.md`: fuente de verdad del modelo y del contrato HTTP.
- Dependencias: Web → Dominio ← Api y Mcp → Dominio. Web, Api y Mcp no se referencian entre sí.

## Arquitectura
- Hexagonal. El Dominio no depende de infraestructura: lo que necesita persistencia lo pide por un puerto (`IRepositorio<Concepto>`), y la Api lo implementa con un adaptador (`Repositorio<Concepto>Ef`).
- Cada módulo se registra con `AddModulo<Nombre>` y publica sus rutas con `Map<Nombre>` desde un archivo de `Endpoints/`. `Program.cs` solo compone.
- `ArquitecturaPruebas` vigila que el Dominio no referencie EF Core, ASP.NET ni `System.Net.Http`.
- SOLID se aplica con las reglas de `.claude/rules/backend.md`.

## Cómo trabajamos
- Código, comentarios, mensajes al usuario y documentación en español.
- Una funcionalidad que cruza capas se hace en este orden: regla en Dominio con su prueba → DTO en `Contratos.cs` → puerto y adaptador → endpoint en Api → método en `ApiCliente` → página en Web.
- Un cambio al modelo o al contrato HTTP actualiza también `docs/modelo-de-dominio.md` o `docs/api.md` en el mismo commit.
- Se trabaja en una rama y se integra con pull request; el hook Guardia bloquea el push a `main`.

## Reglas generales
- IMPORTANTE: si una prueba falla, se corrige el código, no la prueba.
- IMPORTANTE: ningún secreto en el repositorio (contraseñas, claves de API, cadenas de conexión con credenciales).
- Los datos de ejemplo son ficticios.
- No agregues paquetes NuGet fuera de los listados en `plan/01-construir-app-tickets.md` sin preguntar.
