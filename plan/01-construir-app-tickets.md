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
- **Acceso:** cada persona ingresa con alias y clave. Tokens `Bearer` de sesión y personales, como dice `docs/api.md`. Dos niveles: miembro y administrador. Sin ASP.NET Identity y sin paquetes de seguridad: el Dominio decide las reglas y la API implementa el hash con `System.Security.Cryptography`.
- **Puertos HTTP:** API en 5180 y web en 5190, solo HTTP.
- **Alcance:** ingreso con clave, «Mis tickets», tokens personales, usuarios, proyectos, flujo de estados por proyecto, tickets, comentarios, historial, etiquetas y tablero Kanban. Sprints y backlog quedan para la siguiente fase (sección 6 del modelo). El servidor MCP también queda fuera de este encargo: tiene el suyo en `plan/02-construir-mcp-tickets.md`.
- **Genérica:** ningún nombre de cliente en el código, en los nombres de archivo ni en la interfaz. El proyecto de ejemplo llega solo por `data/`.
- **Datos privados:** el repositorio es público. Personas reales y claves iniciales van solo en `data/privado/`, que está en `.gitignore`. No leas, copies ni muestres el contenido de esa carpeta: el sembrador la carga y nada más.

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
- Entidades, enumeraciones, `ErrorDominio`, `NoEncontrado`, `NoAutenticado`, `NoAutorizado`, puertos, servicios y `Contratos.cs`, según `docs/modelo-de-dominio.md`.
- El acceso también es Dominio: `ServicioAcceso`, `ServicioTokens` y las reglas R19 a R27, con los puertos `IProtectorClaves` e `IGeneradorTokens`. En las pruebas, esos dos puertos tienen dobles simples y deterministas.
- Repositorios en memoria en el proyecto de pruebas.
- Pruebas para cada regla R1 a R27: al menos un caso que la cumple y uno que la rompe, comprobando el mensaje.
- Los mensajes de error explican la regla y cómo cumplirla. Ejemplo: «Pasar a Hecho exige una nota de resolución de al menos 10 caracteres.»

### Fase 3 · Persistencia, API y semillas
- `TicketsDbContext` con `Configurar` y `CrearEsquema`, que debe funcionar en una base que ya tiene tablas ajenas. Adaptadores `Repositorio<Concepto>Ef`.
- En PostgreSQL varias personas comparten el esquema `tickets`, y solo una de ellas puede crear tablas (ver la sección 5 de `plan/00-instrucciones-consola.md`). Si `CrearEsquema` necesita crear tablas y la base responde sin permiso (`SqlState` 42501), la API se detiene con este mensaje: «Las tablas de tickets no existen y este usuario no puede crearlas. Pide a quien facilita que arranque la API primero.» Cualquier otro error se propaga tal cual.
- Índices únicos: alias de usuario, clave de proyecto, clave de ticket, nombre de estado por proyecto y hash de token.
- `Sembrador` que carga `data/` en el primer arranque, con el formato de la sección 7 del modelo, solo si no hay proyectos. Así, la API de cada participante arranca sobre un esquema ya sembrado sin intentar escribir las semillas otra vez. La ruta se configura con `Semilla:Ruta`.
- Adaptadores de `Seguridad/` (`ProtectorClavesPbkdf2` y `GeneradorTokens`), el filtro de acceso y el filtro de errores del grupo `/api`, y un archivo de `Endpoints/` por módulo, con todas las rutas de `docs/api.md`.
- El sembrador carga `data/` y después `data/privado/` si existe, calcula el hash de cada `claveInicial` y no la escribe en ningún log. Para tus verificaciones crea tú un `data/privado/usuarios.json` a partir de `data/privado.ejemplo/`, con un administrador de prueba; no uses ni abras uno que ya exista.
- OpenAPI en `/openapi/v1.json`.
- `appsettings.json` con las tres cadenas de conexión de ejemplo, sin credenciales.
- Verificación real: levanta la API con SQLite y recorre con `Invoke-RestMethod` este caso. Pega las respuestas en el resumen, sin tokens ni claves.
  1. `GET /api/proyectos` sin token responde 401.
  2. `POST /api/acceso/ingresar` con una clave equivocada responde 401 con el mensaje de la regla R20; con la correcta devuelve un token.
  3. Con ese token: `GET /api/proyectos` muestra el proyecto de ejemplo con sus conteos y `GET /api/tickets?proyecto=DEP&categoria=PorHacer` devuelve tickets paginados.
  4. `PUT /api/tickets/DEP-10/responsable` con `yo`, y luego `GET /api/yo/tickets` lo incluye.
  5. «Iniciar» DEP-10; «Resolver» sin resolución responde 400 con el mensaje de la regla R12, y con resolución responde bien.
  6. `POST /api/yo/tokens` con el nombre «Prueba MCP». Con el token personal, comenta DEP-10. `GET /api/tickets/DEP-10` muestra el historial con vía «Sesión web» y el comentario con vía «Prueba MCP».
  7. Revoca el token personal y comprueba que ya responde 401.
  8. Detén la API, borra `tickets.db` y el `data/privado/` que creaste para la prueba.

### Fase 4 · Web
- `ApiCliente`, `ErrorApi`, `PaginaBase`, `Formato` y `SesionActual`, con las convenciones del `CLAUDE.md` de la Web, incluida la restauración de la sesión en el primer render.
- Páginas:

  | Ruta | Contenido |
  |---|---|
  | `/ingresar` | Alias y clave. Tras ingresar lleva a «Mis tickets». |
  | `/` | «Mis tickets»: los asignados a quien ingresó que no están en Hecho, en el orden de la regla R27, con su prioridad y su estado. Si no tiene ninguno, lo dice y enlaza a los proyectos. |
  | `/proyectos` | Proyectos, con conteo por categoría de estado. Crear proyecto, solo para administradores. |
  | `/proyectos/{clave}` | Tablero Kanban: una columna por estado, tarjetas con clave, título, tipo, prioridad y responsable. Filtros por responsable, tipo y prioridad. |
  | `/proyectos/{clave}/tickets` | Lista con filtros, búsqueda por texto y paginación. |
  | `/proyectos/{clave}/flujo` | Estados y transiciones del proyecto. Alta, edición y baja solo para administradores. |
  | `/tickets/nuevo` | Formulario de ticket nuevo, con la opción «Asignármelo». |
  | `/tickets/{clave}` | Detalle: campos editables, etiquetas, responsable, transiciones disponibles, comentarios e historial con autor y vía. |
  | `/perfil` | Cambiar la propia clave y administrar tokens personales. El token recién creado se muestra una sola vez, con un botón para copiarlo y un aviso de que no se podrá volver a ver. |
  | `/usuarios` | Solo administradores: crear usuarios, restablecer claves, activar y desactivar. |

- Mover un ticket en el tablero: arrastrando la tarjeta a otra columna y también con un menú de transiciones en la tarjeta, usable con teclado. Las dos vías ejecutan la misma transición. Si la transición exige resolución o motivo, se abre un diálogo que lo pide.
- Cabecera con el nombre «VIAMATICA Tickets», la navegación (Mis tickets, Proyectos), el nombre de quien ingresó y «Salir».
- Identidad y diseño adaptable según `.claude/rules/estilos.md`.
- Estados de carga, vacío y error en cada página.
- Verificación: compila, y deja en el resumen la lista de comprobación manual para revisar en el navegador a 360 px y 1280 px.

### Fase 5 · Motores, documentación y revisión
- README completo: requisitos, cómo ejecutar, cómo elegir motor, cómo usar el esquema compartido `tickets` de PostgreSQL (`scripts/supabase-esquema-tickets.sql` y la sección 5 de `plan/00-instrucciones-consola.md`) y SQL Server con user-secrets, cómo preparar `data/privado/`, cómo crear un token personal y cómo resembrar.
- Revisa que `docs/api.md` y `docs/modelo-de-dominio.md` coinciden con lo construido; corrige lo que haya cambiado.
- Pide una revisión al subagente `revisor-calidad` sobre todo el cambio de la rama y corrige los hallazgos marcados «Corregir ahora».
- No ejecutes nada contra PostgreSQL ni SQL Server: esa prueba la hace la persona con sus credenciales. Deja escritos los pasos.
- Al terminar, propone el push de la rama y la apertura del pull request. No hagas push sin confirmación.

## Lo que no debes hacer

- No implementes sprints, backlog, épicas, adjuntos ni notificaciones. Tampoco registro libre de usuarios, recuperación de clave por correo ni bloqueo por intentos.
- No construyas el servidor MCP en este encargo.
- No escribas contraseñas, claves iniciales, tokens ni cadenas con credenciales en ningún archivo versionado, ni los muestres en tus resúmenes.
- No cambies `data/`, `.claude/` ni los `CLAUDE.md` sin decirlo antes. Si una regla estorba, explica por qué.
- No relajes ni borres una prueba para que pase.
