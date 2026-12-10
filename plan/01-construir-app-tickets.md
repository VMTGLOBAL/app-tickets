# Construir VIAMATICA Tickets

Encargo para Claude Code. Trabaja como arquitecto de software y construye la aplicación descrita aquí, por fases, en este repositorio.

## Antes de escribir código

1. Lee completos `CLAUDE.md`, los `CLAUDE.md` de `src/`, las reglas de `.claude/rules/`, `docs/modelo-de-dominio.md` y `docs/api.md`. Son la fuente de verdad: este encargo dice en qué orden construir, esos archivos dicen qué construir y cómo.
2. Revisa `data/` para conocer el formato real de las semillas.
3. Comprueba el entorno: `dotnet --version` debe ser 10.x y `git status` debe estar limpio en una rama que no sea `main`.
4. Presenta un plan por fases con los archivos que vas a crear en cada una y espera aprobación. Si algo de los documentos se contradice o no se puede cumplir, dilo en el plan en lugar de decidir por tu cuenta.

## Decisiones ya tomadas

No las reabras; si crees que una es un error, dilo y espera respuesta.

- **Stack:** .NET 10, C#. API con Minimal API y EF Core 10. Web con Blazor Web App y renderizado interactivo de servidor. Pruebas con xUnit.
- **Estructura:** monorepositorio con cuatro proyectos y solución `Viamatica.Tickets.slnx` en la raíz.

  | Proyecto | Tipo | Referencia a |
  |---|---|---|
  | `src/Viamatica.Tickets.Dominio` | Biblioteca de clases | nada |
  | `src/Viamatica.Tickets.Api` | Web (Minimal API) | Dominio |
  | `src/Viamatica.Tickets.Web` | Blazor Web App | Dominio |
  | `tests/Viamatica.Tickets.Pruebas` | xUnit | Dominio |

- **Arquitectura:** hexagonal y SOLID, como las describen `CLAUDE.md` y `.claude/rules/backend.md`.
- **Base de datos:** tres motores elegidos por configuración (`Sqlite` por defecto, `PostgreSql`, `SqlServer`). SQLite en `tickets.db` para que el proyecto funcione recién clonado. Tablas con prefijo `tk_`.
- **Acceso:** sin inicio de sesión. Cabeceras `X-Api-Key` y `X-Usuario`, como dice `docs/api.md`.
- **Puertos HTTP:** API en 5180 y web en 5190, solo HTTP.
- **Alcance:** proyectos, flujo de estados por proyecto, tickets, comentarios, historial, etiquetas y tablero Kanban. Sprints y backlog quedan para la siguiente fase (sección 6 del modelo). El servidor MCP también queda fuera: se construye en un taller posterior.
- **Genérica:** ningún nombre de cliente en el código, en los nombres de archivo ni en la interfaz. El proyecto de ejemplo llega solo por `data/`.

## Paquetes NuGet permitidos

| Proyecto | Paquetes |
|---|---|
| Dominio | ninguno |
| Api | `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.SqlServer` y `Npgsql.EntityFrameworkCore.PostgreSQL` en `10.0.*`; `Microsoft.AspNetCore.OpenApi` en `10.0.*` |
| Web | ninguno |
| Pruebas | `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`, `coverlet.collector` |

Cualquier otro paquete se pregunta antes.

## Fases

Cada fase termina con las mismas compuertas: `dotnet build` sin advertencias, `dotnet test` en verde, la skill `/verificar`, un commit con mensaje en español y un resumen corto de lo hecho y de lo que quedó dudoso. Después de cada fase, detente y espera el visto bueno.

### Fase 1 · Esqueleto
- Solución en formato `.slnx` y los cuatro proyectos con sus referencias. `Nullable` e `ImplicitUsings` activados.
- El proyecto Api lleva `UserSecretsId` desde el inicio.
- Los `CLAUDE.md` que ya existen en `src/` se conservan tal cual.
- `launchSettings.json` con los puertos 5180 y 5190.
- `ArquitecturaPruebas`: el Dominio no referencia EF Core, ASP.NET ni `System.Net.Http`.
- La API responde en `/` con una línea que la identifica.

### Fase 2 · Dominio y pruebas
- Entidades, enumeraciones, `ErrorDominio`, `NoEncontrado`, puertos, servicios y `Contratos.cs`, según `docs/modelo-de-dominio.md`.
- Repositorios en memoria en el proyecto de pruebas.
- Pruebas para cada regla R1 a R20: al menos un caso que la cumple y uno que la rompe, comprobando el mensaje.
- Los mensajes de error explican la regla y cómo cumplirla. Ejemplo: «Pasar a Hecho exige una nota de resolución de al menos 10 caracteres.»

### Fase 3 · Persistencia, API y semillas
- `TicketsDbContext` con `Configurar` y `CrearEsquema`, que debe funcionar en una base que ya tiene tablas ajenas. Adaptadores `Repositorio<Concepto>Ef`.
- En PostgreSQL varias personas comparten el esquema `tickets`, y solo una de ellas puede crear tablas (ver la sección 5 de `plan/00-instrucciones-consola.md`). Si `CrearEsquema` necesita crear tablas y la base responde sin permiso (`SqlState` 42501), la API se detiene con este mensaje: «Las tablas de tickets no existen y este usuario no puede crearlas. Pide a quien facilita que arranque la API primero.» Cualquier otro error se propaga tal cual.
- Índices únicos: alias de usuario, clave de proyecto, clave de ticket, y nombre de estado por proyecto.
- `Sembrador` que carga `data/` en el primer arranque, con el formato de la sección 7 del modelo, solo si no hay proyectos. Así, la API de cada participante arranca sobre un esquema ya sembrado sin intentar escribir las semillas otra vez. La ruta se configura con `Semilla:Ruta`.
- `ResolvedorActor`, el filtro de errores del grupo `/api` y un archivo de `Endpoints/` por módulo, con todas las rutas de `docs/api.md`.
- OpenAPI en `/openapi/v1.json`.
- `appsettings.json` con las tres cadenas de conexión de ejemplo, sin credenciales.
- Verificación real: levanta la API con SQLite y recorre con `Invoke-RestMethod` este caso. Pega las respuestas en el resumen.
  1. `GET /api/proyectos` muestra el proyecto de ejemplo con sus conteos.
  2. `GET /api/tickets?proyecto=DEP&categoria=PorHacer` devuelve tickets paginados.
  3. `POST /api/tickets/DEP-10/transiciones` sin cabeceras responde 401.
  4. Con `X-Usuario: mcedeno`: «Iniciar» DEP-10, luego «Resolver» sin resolución responde 400 con el mensaje de la regla R12, y con resolución responde bien.
  5. `GET /api/tickets/DEP-10` muestra el historial de esos cambios y la transición «Reabrir» como disponible.
  6. Detén la API, borra `tickets.db` y deja el repositorio sin cambios de datos.

### Fase 4 · Web
- `ApiCliente`, `ErrorApi`, `PaginaBase`, `Formato` y `SesionActual`, con las convenciones del `CLAUDE.md` de la Web.
- Páginas:

  | Ruta | Contenido |
  |---|---|
  | `/` | Proyectos, con conteo por categoría de estado y acceso a crear proyecto. |
  | `/proyectos/{clave}` | Tablero Kanban: una columna por estado, tarjetas con clave, título, tipo, prioridad y responsable. Filtros por responsable, tipo y prioridad. |
  | `/proyectos/{clave}/tickets` | Lista con filtros, búsqueda por texto y paginación. |
  | `/proyectos/{clave}/flujo` | Estados y transiciones del proyecto, con alta, edición y baja. |
  | `/tickets/nuevo` | Formulario de ticket nuevo. |
  | `/tickets/{clave}` | Detalle: campos editables, etiquetas, responsable, transiciones disponibles, comentarios e historial. |

- Mover un ticket en el tablero: arrastrando la tarjeta a otra columna y también con un menú de transiciones en la tarjeta, usable con teclado. Las dos vías ejecutan la misma transición. Si la transición exige resolución o motivo, se abre un diálogo que lo pide.
- Cabecera con el nombre «VIAMATICA Tickets» y el selector «Actuar como». Sin usuario elegido, las acciones de escritura se muestran desactivadas con un texto que lo explica.
- Identidad y diseño adaptable según `.claude/rules/estilos.md`.
- Estados de carga, vacío y error en cada página.
- Verificación: compila, y deja en el resumen la lista de comprobación manual para revisar en el navegador a 360 px y 1280 px.

### Fase 5 · Motores, documentación y revisión
- README completo: requisitos, cómo ejecutar, cómo elegir motor, cómo usar el esquema compartido `tickets` de PostgreSQL (`scripts/supabase-esquema-tickets.sql` y la sección 5 de `plan/00-instrucciones-consola.md`) y SQL Server con user-secrets, cómo crear una clave de API y cómo resembrar.
- Revisa que `docs/api.md` y `docs/modelo-de-dominio.md` coinciden con lo construido; corrige lo que haya cambiado.
- Pide una revisión al subagente `revisor-calidad` sobre todo el cambio de la rama y corrige los hallazgos marcados «Corregir ahora».
- No ejecutes nada contra PostgreSQL ni SQL Server: esa prueba la hace la persona con sus credenciales. Deja escritos los pasos.
- Al terminar, propone el push de la rama y la apertura del pull request. No hagas push sin confirmación.

## Lo que no debes hacer

- No implementes sprints, backlog, épicas, adjuntos, notificaciones ni inicio de sesión.
- No construyas el servidor MCP.
- No escribas contraseñas, claves de API ni cadenas con credenciales en ningún archivo.
- No cambies `data/`, `.claude/` ni los `CLAUDE.md` sin decirlo antes. Si una regla estorba, explica por qué.
- No relajes ni borres una prueba para que pase.
