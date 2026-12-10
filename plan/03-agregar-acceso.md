# Agregar inicio de sesión y tokens personales

Encargo para Claude Code sobre la app ya construida (las cinco fases de `plan/01-construir-app-tickets.md` y las correcciones de la revisión, incluido el control de concurrencia con `ConflictoDeEdicion`). Reemplaza el selector «Actuar como» y la clave de API compartida por un acceso real: cada persona ingresa con su alias y su clave, ve sus tickets asignados y crea tokens personales para su servidor MCP.

## Antes de escribir código

1. Lee completos `CLAUDE.md`, los `CLAUDE.md` de `src/`, `docs/modelo-de-dominio.md` (sobre todo las reglas R19 a R27 y la sección 7) y `docs/api.md` (secciones 1, 2 y 3). Esos documentos ya describen el resultado: este encargo dice qué cambiar en el código y en qué orden.
2. Lee el código actual del acceso: `Api/Acceso/ResolvedorActor.cs`, `Dominio/Servicios/ServicioUsuarios.cs`, `Dominio/Entidades/Usuario.cs`, `Web/Servicios/SesionActual.cs`, `Web/Servicios/ApiCliente.cs`, `Web/Components/PaginaBase.cs` y `Web/Components/Compartido/SelectorActor.razor`.
3. Presenta un plan con las cuatro fases de abajo y la lista de archivos de cada una. Espera aprobación.

## Decisiones ya tomadas

- **Sin ASP.NET Identity ni paquetes nuevos.** Las reglas de acceso son Dominio. El hash de claves y la generación de tokens son adaptadores de la Api, con `System.Security.Cryptography`.
- **Tokens opacos, no JWT.** 32 bytes aleatorios en Base64Url. La base guarda su SHA-256; el token en claro solo sale en la respuesta que lo crea.
- **Claves con PBKDF2-SHA256**, sal aleatoria de 16 bytes y 600.000 iteraciones, guardadas como `pbkdf2-sha256$600000$<sal>$<hash>`. Si el alias no existe, igual se calcula un hash de descarte, para que el tiempo de respuesta no revele qué alias existen.
- **Desaparecen** `TipoUsuario`, el usuario de integración, las cabeceras `X-Usuario` y `X-Api-Key`, y las claves `Acceso:PermitirCabeceraUsuario` e `Integraciones:Claves` de `appsettings.json`. Una integración usa el token personal de una persona.
- **Lecturas también con token** (regla R19). La web y el MCP siempre van autenticados.
- **Web sin prerenderizado** y sesión en `ProtectedLocalStorage`, como dice el `CLAUDE.md` de la web.
- **Las pruebas se adaptan.** Cambian firmas (`int actorId` pasa a `Actor actor`) y desaparece el tipo de usuario: actualiza las pruebas existentes para que compilen, sin relajar ninguna aserción. Las pruebas de comportamiento que se elimina (cabeceras, usuario de integración) se reemplazan por las de las reglas nuevas. Esto no contradice la regla de `CLAUDE.md`: no se corrige una prueba para que pase, se adapta a un contrato que cambió a propósito.

## Fase A · Dominio y pruebas

**Entidades y tipos**
- `Usuario`: quita `Tipo`; agrega `EsAdministrador` y `HashClave`. `Usuario.Crear(alias, nombre, correo, esAdministrador, activo)`. Agrega `PuedeIngresar` (activo y con clave), `AsignarClave(string hash)` y la validación de la regla R21 para la clave en claro, antes de pedir el hash.
- `TokenAcceso` con los campos de la sección 2 del modelo y `TipoToken { Sesion, Personal }`. Métodos que nombren las reglas: `EstaVigente(fecha)`, `Revocar()`, `RegistrarUso(fecha)` (solo si pasaron 5 minutos desde el último).
- `Actor`: `record Actor(int UsuarioId, string Alias, string Nombre, bool EsAdministrador, string Via)`, con `ExigirAdministrador()` que lanza `NoAutorizado`.
- `Comentario` y `CambioTicket` reciben `Via`.
- Errores: renombra `ActorNoValido` a `NoAutenticado` y agrega `NoAutorizado`.

**Puertos**
- `IRepositorioUsuarios`: agrega lo necesario para crear y modificar usuarios, separando lectura y escritura si hace falta, como ya está hecho con proyectos y tickets.
- `IRepositorioTokens`, `IProtectorClaves` e `IGeneradorTokens`, según la sección 5 del modelo.

**Servicios**
- `ServicioAcceso`: `IngresarAsync(alias, clave, fecha)` devuelve el token en claro, su vencimiento y el usuario; `IdentificarAsync(token, fecha)` devuelve el `Actor` o lanza `NoAutenticado`; `SalirAsync`; `CambiarClaveAsync`.
- `ServicioTokens`: crear, listar y revocar tokens personales del actor.
- `ServicioUsuarios`: quita `ResolverActorAsync`. Agrega crear usuario, restablecer clave y activar o desactivar, todos con `actor.ExigirAdministrador()`.
- En `ServicioProyectos` y `ServicioFlujo`, las operaciones que cambian algo reciben `Actor` y exigen administrador (regla R26).
- En todos los servicios y en los métodos de `Ticket`, reemplaza `int actorId` por `Actor actor`, para que el historial y los comentarios guarden la vía.
- `ServicioTickets.MisTicketsAsync(actor)` con el orden de la regla R27. El valor `yo` en `responsable` (filtros, creación y asignación) se resuelve al alias del actor.
- `Contratos.cs`: quita `TipoUsuario` de `UsuarioDto` y agrega `EsAdministrador`; agrega `Via` a `ComentarioDto` y `CambioDto`; agrega los `record` de ingreso, perfil, tokens y administración de usuarios.

**Pruebas**
- En `Dobles/`: `RepositorioTokensEnMemoria`, un `ProtectorClavesFalso` determinista (por ejemplo, `falso:` más la clave) y un `GeneradorTokensFalso` con un contador.
- `Escenario`: reemplaza el usuario de integración por un administrador y agrega un `Actor` para cada usuario.
- Pruebas de R19 a R27: al menos un caso que cumple y uno que rompe cada regla, comprobando el mensaje. Incluye: el mismo mensaje para alias inexistente y para clave equivocada; token vencido, revocado y de usuario inactivo; el sexto token personal; cambiar la clave revoca las otras sesiones pero no los tokens personales; un miembro no puede crear proyectos ni editar el flujo; el orden de «mis tickets».
- `ArquitecturaPruebas` sigue igual y debe pasar.

## Fase B · Api, base de datos y semillas

- Borra `Acceso/ResolvedorActor.cs` y las claves de configuración que ya no se usan.
- `Seguridad/ProtectorClavesPbkdf2` y `Seguridad/GeneradorTokens`, registrados en un `ModuloAcceso`.
- `Acceso/FiltroAcceso`: filtro del grupo `/api`, registrado después de `FiltroErroresApi` para que los errores de acceso salgan con su código. Lee `Authorization: Bearer`, llama a `ServicioAcceso.IdentificarAsync` y deja el `Actor` en `HttpContext.Items`. Una extensión `HttpContext.Actor()` lo entrega a los endpoints. La ruta de ingreso se marca con metadatos propios para que el filtro la deje pasar.
- `FiltroErroresApi`: `NoAutenticado` → 401 y `NoAutorizado` → 403.
- `Endpoints/AccesoEndpoints.cs` con las rutas de «Acceso y perfil» de `docs/api.md`, y las rutas nuevas de usuarios en `UsuariosEndpoints.cs`. Todos los endpoints de escritura dejan de recibir `ResolvedorActor` y usan `HttpContext.Actor()`.
- `TicketsDbContext`: tabla `tk_tokens` con índice único en `Hash`; columnas nuevas en `tk_usuarios`, `tk_comentarios` y `tk_historial`.
- `Semillas.cs`: `UsuarioSemilla(Alias, Nombre, Correo, EsAdministrador, Activo, ClaveInicial)` y `TicketSemilla.Numero` opcional.
- `Sembrador`: separa la carga pública, que sigue igual (solo si no hay proyectos), de la carga de `data/privado/`, que corre en cada arranque con las reglas de la sección 7 del modelo. Lo sembrado lleva la vía «Semilla». Agrega el aviso del log cuando nadie puede ingresar.
- **Este cambio altera tablas que ya existen.** `CrearEsquema` solo crea las que faltan, así que la base local hay que crearla de nuevo: detén la API y borra `src/Viamatica.Tickets.Api/tickets.db`. El esquema `tickets` de Supabase todavía está vacío y no necesita nada.
- Verificación real con SQLite. Crea un `data/privado/usuarios.json` de prueba a partir de `data/privado.ejemplo/`, con un administrador y un miembro; no abras ni uses otro que ya exista. Recorre con `Invoke-RestMethod` el caso de la fase 3 de `plan/01-construir-app-tickets.md` y pega las respuestas en el resumen, sin tokens ni claves. Agrega estos pasos:
  1. El miembro recibe 403 al crear un proyecto.
  2. Arrancar la API una segunda vez no duplica usuarios ni tickets privados.
  3. Al terminar, borra `tickets.db` y el `data/privado/` que creaste.

## Fase C · Web

- `App.razor`: `Routes` y `HeadOutlet` con `new InteractiveServerRenderMode(prerender: false)`.
- `SesionActual`: token, usuario (alias, nombre, si es administrador) y vencimiento. `RestaurarAsync` lee `ProtectedLocalStorage` una sola vez por circuito; `IniciarAsync` y `CerrarAsync` lo escriben y lo borran. Sigue avisando con el evento `Cambio`. Si el token guardado venció, la sesión queda cerrada.
- `ErrorApi` lleva el código HTTP. `ApiCliente` envía `Authorization: Bearer` en todas las llamadas y suma los métodos de acceso, perfil, tokens y usuarios.
- `PaginaBase`: antes de `CargarAsync`, restaura la sesión. Sin sesión, redirige a `/ingresar?volver=<ruta actual>`. Si la API responde 401, cierra la sesión y redirige igual. Expone `EsAdministrador`. Una página pública lo indica sobrescribiendo una propiedad, y solo `/ingresar` lo es.
- Borra `SelectorActor.razor` y `AvisoSinActor.razor`, y todo uso de `PuedeEscribir` que dependía del selector.
- `MainLayout`: la marca, la navegación (Mis tickets, Proyectos y, para administradores, Usuarios), el nombre de quien ingresó con enlace a Perfil y el botón «Salir». En `/ingresar` se muestra solo la marca.
- Páginas:

  | Ruta | Cambio |
  |---|---|
  | `/ingresar` | Nueva. Alias y clave, con sus `<label>`. Muestra el mensaje de la API tal cual. Tras ingresar, vuelve a `volver` o va a `/`. |
  | `/` | Pasa a ser «Mis tickets»: tarjetas con clave, prioridad, tipo, estado y título, en el orden de la API. Sin tickets, lo dice y enlaza a Proyectos. |
  | `/proyectos` | Nueva ruta para la lista de proyectos que hoy está en `Inicio.razor`. «Crear proyecto» solo para administradores. |
  | `/proyectos/{clave}/flujo` | Edición solo para administradores; los demás ven el flujo. |
  | `/tickets/nuevo` | Casilla «Asignármelo». |
  | `/tickets/{clave}` | Botón «Asignármelo» cuando no es suyo; el historial y los comentarios muestran la vía. |
  | `/perfil` | Nueva. Cambiar la clave y administrar tokens personales. El token recién creado se muestra una sola vez, con un botón para copiarlo y un aviso de que no se podrá volver a ver. |
  | `/usuarios` | Nueva, solo administradores: crear usuarios, restablecer claves, activar y desactivar. |

- Revisa los enlaces que hoy llevan a `/` esperando la lista de proyectos y apúntalos a `/proyectos`.
- Estilos según `.claude/rules/estilos.md`, adaptables a celular.
- Verificación: compila y deja en el resumen la lista de comprobación de la sección 4 de `plan/00-instrucciones-consola.md`.

## Fase D · Cierre

- Revisa que `docs/api.md` y `docs/modelo-de-dominio.md` coincidan con lo construido; corrige lo que haya cambiado.
- Actualiza el README: reemplaza todo lo que explica `X-Usuario`, `X-Api-Key`, `Acceso:PermitirCabeceraUsuario`, `Integraciones:Claves` y el usuario de integración por cómo preparar `data/privado/`, cómo ingresar, cómo crear un token personal y cómo usarlo con `Authorization: Bearer`. Conserva el resto del README tal como está.
- Busca y elimina cualquier resto de `X-Usuario`, `X-Api-Key`, `Actuar como`, `TipoUsuario`, `ResolvedorActor` e `Integraciones` en el código, la configuración y la documentación.
- Pide una revisión al subagente `revisor-calidad` sobre todo el cambio y corrige lo marcado «Corregir ahora».
- Al terminar, propone el push de la rama y la apertura del pull request. No hagas push sin confirmación.

Cada fase termina con `dotnet build` sin advertencias, `dotnet test` en verde, la skill `/verificar`, un commit en español y un resumen corto. Detente al final de cada fase.

## Lo que no debes hacer

- No escribas claves ni tokens en el código, en archivos versionados, en logs ni en tus resúmenes.
- No guardes el token en claro ni lo pongas en una URL.
- No agregues registro libre de usuarios, recuperación de clave por correo, bloqueo por intentos ni JWT.
- No abras, copies ni muestres el contenido de `data/privado/` si ya existe.
