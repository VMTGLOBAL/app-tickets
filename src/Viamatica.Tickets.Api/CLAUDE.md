# Viamatica.Tickets.Api (Minimal API)

- `Program.cs` solo compone: configuración, `AddModulo<Nombre>()`, creación del esquema, siembra y `Map<Nombre>()`. No declares rutas ni consultas ahí.
- Cada módulo tiene dos archivos: `Modulo<Nombre>.cs` (registra puerto, adaptador y servicios como Scoped) y `Endpoints/<Nombre>Endpoints.cs` (método de extensión `Map<Nombre>` sobre el grupo `/api`).
- Un endpoint solo traduce HTTP: lee la solicitud, resuelve el actor, llama a un servicio del Dominio y devuelve su resultado. No recibe `TicketsDbContext`.
- Toda ruta de `/api`, de lectura o de escritura, exige `Authorization: Bearer`; la única excepción es ingresar, marcada con `PermitirSinToken`. `FiltroAcceso` arma el `Actor` y el endpoint lo toma con `HttpContext.Actor()`.
- Los errores salen por el filtro del grupo `/api`: `ErrorDominio` → 400, `NoAutenticado` → 401, `NoAutorizado` → 403 y `NoEncontrado` → 404, todos con `RespuestaError`. No devuelvas `Results.BadRequest` ni `Results.NotFound` a mano.
- El hash de claves y la generación de tokens son adaptadores de `Seguridad/`; las reglas de acceso están en el Dominio.
- La fecha se toma una vez por solicitud (`DateTime.UtcNow`) y se pasa al servicio.
- Las rutas identifican al proyecto por su clave (`VIA`) y al ticket por su clave (`VIA-12`), nunca por el Id interno. Así las usa una persona, la web y un servidor MCP.
- Toda ruta lleva `WithName` y `WithSummary` en español: de ahí sale `/openapi/v1.json`, que es el contrato para las integraciones.
- Un cambio de ruta, parámetro o respuesta se refleja en `docs/api.md` en el mismo commit.
- Las claves y los tokens nunca se escriben en logs, en mensajes de error ni en una URL. El token en claro solo sale en la respuesta que lo crea.
