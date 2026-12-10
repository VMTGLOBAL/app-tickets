# Modelo de dominio

Fuente de verdad de las entidades y reglas de VIAMATICA Tickets. Si el código y este documento difieren, se corrige uno de los dos en el mismo commit.

## 1. Evaluación frente a Jira

Jira sirve de modelo. Se toma lo que hace falta para gestionar tickets de desarrollo y conectarlos con un agente por MCP, y se deja fuera lo que solo agrega configuración.

| Concepto de Jira | Aquí | Decisión |
|---|---|---|
| Project | `Proyecto` | Se toma. La clave (`VIA`) da el prefijo de los tickets. |
| Issue | `Ticket` | Se toma. Se identifica por su clave (`VIA-12`). |
| Issue type | `TipoTicket` | Enumeración fija: Error, Tarea, Historia, Mejora. Épicas y subtareas quedan fuera. |
| Priority | `Prioridad` | Enumeración fija: Baja, Media, Alta, Critica. |
| Status y status category | `Estado` y `CategoriaEstado` | Se toman. La categoría (PorHacer, EnCurso, Hecho) da el significado; el nombre es libre. |
| Workflow y transition | `Transicion` | Se toma, simplificado: cada proyecto es dueño de su flujo. No hay esquemas de flujo compartidos entre proyectos. |
| Reporter y assignee | `InformanteId` y `ResponsableId` | Se toman. |
| Comment | `Comentario` | Se toma, solo texto. |
| Changelog | `CambioTicket` | Se toma: quién, cuándo, qué campo, valor anterior y nuevo. |
| Labels | `EtiquetaTicket` | Se toma como texto libre normalizado. |
| Resolution | `Resolucion` y `CommitSolucion` | Se toma y se amplía con el commit, porque el flujo es de desarrollo. |
| Rank | `Orden` | Se toma: posición del ticket dentro de su columna. |
| Board | Tablero | Es una consulta (columnas = estados del proyecto), no una entidad. |
| User | `Usuario` | Se toma. Cada persona entra con su alias y su clave. |
| API token | `TokenAcceso` | Se toma: cada usuario crea tokens personales para sus integraciones, como un servidor MCP. Lo que haga el token queda a nombre de su dueño. |
| Sprint y backlog | — | Siguiente fase. Ver la sección 6. |
| Epic, sub-task, issue links | — | Fuera de alcance. |
| Components, versions, attachments | — | Fuera de alcance. |
| Permission schemes, roles | `EsAdministrador` | Simplificado a dos niveles: miembro y administrador. |

## 2. Entidades

### Usuario
| Campo | Tipo | Nota |
|---|---|---|
| Id | int | |
| Alias | string | Único, minúsculas, sin espacios: inicial del nombre y apellido (`lparedes`). Con él se ingresa y así lo nombran la API y las semillas. |
| Nombre | string | |
| Correo | string | |
| HashClave | string | Resultado de `IProtectorClaves`. Vacío: el usuario existe pero no puede ingresar. Nunca sale en una respuesta de la API. |
| EsAdministrador | bool | |
| Activo | bool | |

### TokenAcceso
| Campo | Tipo | Nota |
|---|---|---|
| Id | int | |
| UsuarioId | int | Dueño del token. |
| Nombre | string | «Sesión web» o el nombre que le dio su dueño («MCP en Claude Code»). |
| Tipo | `TipoToken` | Sesion o Personal. |
| Hash | string | SHA-256 del token, en hexadecimal. El token en claro no se guarda. Único. |
| Prefijo | string | Primeros 8 caracteres del token, para reconocerlo en la lista. |
| CreadoEl | DateTime | UTC. |
| ExpiraEl | DateTime? | Los de sesión expiran; los personales no. |
| UltimoUsoEl | DateTime? | UTC. Se actualiza como mucho una vez cada 5 minutos, para no escribir en cada lectura. |
| Revocado | bool | |

### Proyecto (raíz de agregado, dueño de su flujo)
| Campo | Tipo | Nota |
|---|---|---|
| Id | int | |
| Clave | string | Única, de 2 a 10 letras mayúsculas. No cambia después de crear. |
| Nombre | string | |
| Descripcion | string | |
| LiderId | int | Usuario activo. |
| SiguienteNumero | int | Número que recibirá el próximo ticket. Empieza en 1. |
| Archivado | bool | |
| Estados | lista de `Estado` | |
| Transiciones | lista de `Transicion` | |

### Estado
| Campo | Tipo | Nota |
|---|---|---|
| Id | int | |
| ProyectoId | int | |
| Nombre | string | Único dentro del proyecto. |
| Categoria | `CategoriaEstado` | PorHacer, EnCurso o Hecho. |
| Orden | int | Posición de la columna en el tablero. |
| EsInicial | bool | Estado en el que nace un ticket. |

### Transicion
| Campo | Tipo | Nota |
|---|---|---|
| Id | int | |
| ProyectoId | int | |
| Nombre | string | Verbo que ve el usuario: «Iniciar», «Resolver», «Reabrir». |
| EstadoOrigenId | int | |
| EstadoDestinoId | int | |

### Ticket (raíz de agregado)
| Campo | Tipo | Nota |
|---|---|---|
| Id | int | |
| ProyectoId | int | |
| Numero | int | Consecutivo dentro del proyecto. |
| Clave | string | `<ClaveProyecto>-<Numero>`. Única. Se guarda para buscar por ella. |
| Tipo | `TipoTicket` | |
| Titulo | string | De 5 a 150 caracteres. |
| Descripcion | string | Hasta 8.000 caracteres. Texto plano. |
| Prioridad | `Prioridad` | Media por defecto. |
| EstadoId | int | |
| InformanteId | int | Quien lo creó. |
| ResponsableId | int? | Sin responsable al nacer. |
| Orden | int | Posición dentro de su columna. |
| CreadoEl | DateTime | UTC. |
| ActualizadoEl | DateTime | UTC. Cambia con cada modificación, comentario incluido. |
| ResueltoEl | DateTime? | Solo mientras está en un estado de categoría Hecho. |
| Resolucion | string | Nota de solución. Vacía si no está resuelto. |
| CommitSolucion | string | Hash del commit. Opcional. |
| Etiquetas | lista de `EtiquetaTicket` | |
| Comentarios | lista de `Comentario` | |
| Historial | lista de `CambioTicket` | |

### Comentario
`Id`, `TicketId`, `AutorId`, `Via`, `Texto` (de 1 a 4.000 caracteres), `Fecha` (UTC). No se edita ni se borra. `Via` es el nombre del token con el que se hizo: «Sesión web» o, por ejemplo, «MCP en Claude Code». Lo que carga el sembrador lleva la vía «Semilla».

### CambioTicket
`Id`, `TicketId`, `AutorId`, `Via`, `Fecha` (UTC), `Campo`, `ValorAnterior`, `ValorNuevo`. Los valores se guardan como el texto que vería una persona (el nombre del estado, no su Id). `Via` es el nombre del token con el que se hizo el cambio: así el historial distingue lo hecho en la web de lo hecho por una integración.

### EtiquetaTicket
`TicketId`, `Nombre`. El nombre se normaliza: minúsculas, sin tildes (la «ñ» se conserva) y espacios como guion. Una etiqueta de más de 30 caracteres se rechaza.

## 3. Reglas de negocio

Cada regla tiene un número para citarla en las pruebas y en los tickets.

**Proyectos y flujo**
- R1. La clave del proyecto tiene de 2 a 10 letras mayúsculas (A–Z) y no se repite.
- R2. Un proyecto nuevo nace con el flujo por defecto de la sección 4.
- R3. Un flujo válido tiene exactamente un estado inicial, de categoría PorHacer, y al menos un estado de categoría Hecho.
- R4. El nombre de un estado no se repite dentro del proyecto.
- R5. No se elimina un estado que tiene tickets, que es el inicial o que es el único de categoría Hecho. Al eliminar un estado se eliminan sus transiciones. Tampoco se cambia la categoría de un estado que tiene tickets.
- R6. Una transición une dos estados distintos del mismo proyecto y no se duplica (mismo origen y destino).
- R7. Un proyecto archivado no admite tickets nuevos ni ningún cambio en los existentes: ni comentarios, ni transiciones, ni cambios en el flujo. Sí se puede consultar.

**Tickets**
- R8. Un ticket nace en el estado inicial de su proyecto, al final de esa columna, sin responsable, con prioridad Media si no se indica otra, y toma el `SiguienteNumero` del proyecto. Un número nunca se reutiliza.
- R9. El título tiene de 5 a 150 caracteres después de quitar espacios de los extremos.
- R10. El informante y el responsable son usuarios activos.
- R11. Un ticket solo cambia de estado por una transición que exista en su proyecto desde su estado actual.
- R12. Pasar a un estado de categoría Hecho desde otra categoría exige una nota de resolución de al menos 10 caracteres. El commit es opcional; si se indica, tiene de 7 a 40 caracteres hexadecimales. Se registra `ResueltoEl`.
- R13. Salir de la categoría Hecho (reabrir) exige un motivo de al menos 10 caracteres, que se guarda como comentario, y limpia `Resolucion`, `CommitSolucion` y `ResueltoEl`. Entre dos estados de categoría Hecho no se pide nada y la resolución se conserva.
- R14. Un ticket en categoría Hecho no admite cambios de título, descripción, tipo, prioridad, responsable ni etiquetas hasta que se reabra. Sí admite comentarios.
- R15. Un ticket lleva como máximo 8 etiquetas, sin repetir: las que quedan iguales al normalizarlas cuentan como una.
- R16. Un comentario tiene de 1 a 4.000 caracteres y su autor es un usuario activo.
- R17. Cada cambio de título, descripción, tipo, prioridad, estado, responsable o etiquetas agrega una entrada al historial con el autor, la vía y la fecha. Un cambio que deja el mismo valor no agrega nada.
- R18. Al cambiar de estado, el ticket queda al final de la columna de destino.

**Acceso**
- R19. Toda llamada a la API, de lectura o de escritura, exige un token válido: que exista, no esté revocado ni vencido y sea de un usuario activo. La única excepción es ingresar.
- R20. Se ingresa con alias y clave. Si el alias no existe, la clave no coincide, el usuario está inactivo o no tiene clave, la respuesta es la misma: «Alias o clave incorrectos.»
- R21. Una clave tiene al menos 8 caracteres. Se guarda solo su hash, con sal propia de cada usuario.
- R22. Ingresar crea un token de sesión que vence a las 12 horas. Salir lo revoca.
- R23. Un usuario crea tokens personales con un nombre de 3 a 40 caracteres, hasta 5 activos. El token en claro se muestra una sola vez, al crearlo. Su dueño puede revocarlo cuando quiera. Solo se crean con una sesión abierta (un token personal no crea otros) y no pueden llamarse «Sesión web» ni «Semilla», para que la vía no engañe.
- R24. Lo que se hace con un token queda a nombre de su dueño, y el nombre del token queda como vía en el historial y en los comentarios.
- R25. Cambiar la propia clave exige la clave actual y revoca los demás tokens de sesión del usuario. Los tokens personales siguen vigentes.
- R26. Solo un administrador crea usuarios, restablece claves, activa o desactiva usuarios, crea o archiva proyectos y edita el flujo. Desactivar un usuario revoca todos sus tokens. Un administrador no puede desactivarse a sí mismo.
- R27. «Mis tickets» son los tickets cuyo responsable es quien consulta y cuyo estado no es de categoría Hecho, ordenados por prioridad (Critica, Alta, Media, Baja) y, a igual prioridad, del más antiguo al más reciente.

`ServicioAcceso` aplica R19, R20, R22 y R25 y lanza `NoAutenticado`. Las acciones de R26 lanzan `NoAutorizado` cuando el actor no es administrador.

**Límites de longitud**

| Dato | Caracteres |
|---|---|
| Nombre del proyecto (obligatorio) | 1 a 100 |
| Descripción del proyecto | hasta 2.000 |
| Nombre de estado o de transición | 1 a 50 |
| Nota de resolución y motivo de reapertura | 10 a 4.000 |

## 4. Flujo por defecto

| Estado | Categoría | Orden | Inicial |
|---|---|---|---|
| Por hacer | PorHacer | 1 | Sí |
| En curso | EnCurso | 2 | |
| En revisión | EnCurso | 3 | |
| Hecho | Hecho | 4 | |

| Transición | Origen | Destino |
|---|---|---|
| Iniciar | Por hacer | En curso |
| Detener | En curso | Por hacer |
| Enviar a revisión | En curso | En revisión |
| Devolver | En revisión | En curso |
| Aprobar | En revisión | Hecho |
| Resolver | En curso | Hecho |
| Reabrir | Hecho | Por hacer |

## 5. Puertos y servicios

Puertos del Dominio. Cada uno expone solo lo que usan sus servicios; la lista de métodos la define quien implementa, con este criterio.

| Puerto | Para qué |
|---|---|
| `IRepositorioUsuarios` | Listar usuarios, buscar por alias o Id, agregar y guardar. |
| `IRepositorioTokens` | Buscar un token por su hash, listar los de un usuario, agregar, guardar y revocar en bloque los de un usuario. |
| `IProtectorClaves` | Calcular el hash de una clave y verificar una clave contra su hash. El algoritmo es infraestructura. |
| `IGeneradorTokens` | Generar un token aleatorio y calcular su hash. |
| `IConsultaProyectos` | Lecturas: listar, leer por clave o Id con su flujo y contar tickets por estado. |
| `IRepositorioProyectos` | Escrituras: buscar para editar y guardar un proyecto. |
| `IConsultaTickets` | Lecturas: leer por clave (con y sin detalle), consultar con filtros y paginación, y listar para el tablero. |
| `IRepositorioTickets` | Escrituras: buscar para editar, agregar, guardar y dar la siguiente posición de una columna. |

Las lecturas y las escrituras van en puertos separados para que cada servicio dependa solo de lo que usa. En `Datos/`, un mismo adaptador puede implementar los dos.

Dos escrituras simultáneas no pueden tomar el mismo número de ticket: `IRepositorioTickets.AgregarAsync` lanza `ConflictoDeNumero` y `ServicioTickets` reintenta con el siguiente.

Dos escrituras simultáneas sobre un mismo ticket tampoco entran las dos: `ActualizadoEl` sirve de control de concurrencia y `IRepositorioTickets.GuardarAsync` lanza `ConflictoDeEdicion` (un `ErrorDominio` que pide volver a cargarlo). Los comentarios son la excepción: como solo añaden, `ServicioComentarios` vuelve a leer el ticket y reintenta.

Quien actúa llega a cada servicio como `Actor`: un `record` con el Id, el alias, el nombre y si es administrador, más el nombre del token (la vía). Lo arma `ServicioAcceso` a partir del token.

Servicios de caso de uso, también en el Dominio:

| Servicio | Casos de uso |
|---|---|
| `ServicioAcceso` | Ingresar, salir, identificar al dueño de un token y cambiar la propia clave. |
| `ServicioTokens` | Crear, listar y revocar tokens personales. |
| `ServicioUsuarios` | Listar usuarios. Como administrador: crear, restablecer clave, activar y desactivar. |
| `ServicioProyectos` | Crear, listar, consultar y archivar proyectos. |
| `ServicioFlujo` | Agregar, renombrar, reordenar y eliminar estados; agregar y eliminar transiciones. |
| `ServicioTickets` | Crear, editar, asignar y etiquetar tickets; consultarlos con filtros; listar «mis tickets». |
| `ServicioTransiciones` | Listar las transiciones disponibles de un ticket y ejecutar una. |
| `ServicioComentarios` | Comentar un ticket. |
| `ServicioTablero` | Armar el tablero de un proyecto. |

## 6. Siguiente fase: sprints y backlog

No se implementan ahora. El modelo queda listo así:

- `Ticket.Orden` ya existe y sirve de posición en un backlog.
- El tablero es una consulta filtrable. Agregar «solo el sprint activo» es un filtro más, no un rediseño.
- Un `Sprint` será una entidad nueva del proyecto (nombre, fechas, estado Planeado, Activo o Cerrado) con su puerto `IRepositorioSprints` y su `ServicioSprints`.
- `Ticket` recibirá un `SprintId` opcional y un método `MoverASprint` que registre el cambio en el historial, igual que el resto.
- El backlog será la consulta de tickets sin sprint que no están en categoría Hecho, ordenados por `Orden`.
- Ninguna regla actual depende de que no existan sprints.

## 7. Formato de las semillas (`data/`)

La API carga estos archivos en el primer arranque, si no hay proyectos. Las referencias usan alias, claves y nombres, nunca Ids. `data/privado/` se carga aparte, en cada arranque (ver al final).

- `usuarios.json`: lista de `{ alias, nombre, correo, esAdministrador, activo, claveInicial }`. `claveInicial` es opcional: sin ella el usuario existe pero no puede ingresar.
- `proyectos.json`: lista de `{ clave, nombre, descripcion, lider, estados: [{ nombre, categoria, orden, esInicial }], transiciones: [{ nombre, origen, destino }] }`.
- `tickets.json`: lista de `{ proyecto, numero, tipo, titulo, descripcion, prioridad, estado, informante, responsable, etiquetas, creadoEl, resueltoEl, resolucion, commit, comentarios: [{ autor, texto, fecha }] }`. Las fechas van en UTC con formato ISO 8601. `numero` es opcional: sin él, el ticket toma el siguiente número de su proyecto.

El sembrador respeta el `numero` de cada ticket, deja `SiguienteNumero` en el mayor más uno y no pasa por las transiciones: carga el estado tal como viene. Si una semilla rompe una regla (alias inexistente, estado que no es del proyecto), la API no arranca y dice cuál. Carga todo o nada.

Lo que las semillas no traen se deduce así: `Orden` sigue el `numero` dentro de cada estado, `ActualizadoEl` es la fecha más reciente entre la creación, la resolución y el último comentario, y no hay historial. Un ticket en categoría Hecho necesita `resueltoEl` y una `resolucion` válida; los demás no llevan resolución, commit ni fecha de resolución.

**Datos públicos y datos privados.** El repositorio es público, así que `data/` solo lleva personas ficticias y ninguna clave. Las personas reales y sus claves iniciales van en `data/privado/`, que está en `.gitignore` y admite los mismos `usuarios.json` y `tickets.json`. `data/privado.ejemplo/` muestra el formato.

`data/privado/` se carga en cada arranque, después de las semillas públicas, y nunca duplica:
- Un usuario de `data/privado/usuarios.json` se crea solo si su alias no existe. Si ya existe no se toca: ni su clave ni sus datos.
- Un ticket de `data/privado/tickets.json` se crea solo si su responsable se creó en ese mismo arranque. Así, volver a arrancar no repite tickets.

El sembrador calcula el hash de cada `claveInicial` con `IProtectorClaves` y nunca la guarda ni la escribe en un log. Una clave de menos de 8 caracteres detiene el arranque y dice de qué alias es.

Sin `data/privado/` nadie puede ingresar, porque ningún usuario público tiene clave. Si al arrancar no existe ningún usuario activo con clave, la API lo avisa en el log con una línea que explica cómo crear `data/privado/` a partir de `data/privado.ejemplo/`.
