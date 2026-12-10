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
| User | `Usuario` | Se toma, con dos tipos: Persona e Integracion. |
| Sprint y backlog | — | Siguiente fase. Ver la sección 6. |
| Epic, sub-task, issue links | — | Fuera de alcance. |
| Components, versions, attachments | — | Fuera de alcance. |
| Permission schemes, roles | — | Fuera de alcance: no hay inicio de sesión. |

## 2. Entidades

### Usuario
| Campo | Tipo | Nota |
|---|---|---|
| Id | int | |
| Alias | string | Único, minúsculas, sin espacios (`lparedes`, `claude`). Es como lo nombran las cabeceras y las semillas. |
| Nombre | string | |
| Correo | string | Puede ir vacío en una integración. |
| Tipo | `TipoUsuario` | Persona o Integracion. |
| Activo | bool | |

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
`Id`, `TicketId`, `AutorId`, `Texto` (de 1 a 4.000 caracteres), `Fecha` (UTC). No se edita ni se borra.

### CambioTicket
`Id`, `TicketId`, `AutorId`, `Fecha` (UTC), `Campo`, `ValorAnterior`, `ValorNuevo`. Los valores se guardan como el texto que vería una persona (el nombre del estado, no su Id).

### EtiquetaTicket
`TicketId`, `Nombre`. El nombre se normaliza: minúsculas, sin tildes, espacios como guion, hasta 30 caracteres.

## 3. Reglas de negocio

Cada regla tiene un número para citarla en las pruebas y en los tickets.

**Proyectos y flujo**
- R1. La clave del proyecto tiene de 2 a 10 letras mayúsculas (A–Z) y no se repite.
- R2. Un proyecto nuevo nace con el flujo por defecto de la sección 4.
- R3. Un flujo válido tiene exactamente un estado inicial, de categoría PorHacer, y al menos un estado de categoría Hecho.
- R4. El nombre de un estado no se repite dentro del proyecto.
- R5. No se elimina un estado que tiene tickets, que es el inicial o que es el único de categoría Hecho. Al eliminar un estado se eliminan sus transiciones.
- R6. Una transición une dos estados distintos del mismo proyecto y no se duplica (mismo origen y destino).
- R7. Un proyecto archivado no admite tickets nuevos ni cambios en los existentes. Sí se puede consultar.

**Tickets**
- R8. Un ticket nace en el estado inicial de su proyecto, sin responsable, con prioridad Media si no se indica otra, y toma el `SiguienteNumero` del proyecto. Un número nunca se reutiliza.
- R9. El título tiene de 5 a 150 caracteres después de quitar espacios de los extremos.
- R10. El informante y el responsable son usuarios activos. Una integración puede ser responsable.
- R11. Un ticket solo cambia de estado por una transición que exista en su proyecto desde su estado actual.
- R12. Pasar a un estado de categoría Hecho exige una nota de resolución de al menos 10 caracteres. El commit es opcional; si se indica, tiene de 7 a 40 caracteres hexadecimales. Se registra `ResueltoEl`.
- R13. Salir de un estado de categoría Hecho (reabrir) exige un motivo de al menos 10 caracteres, que se guarda como comentario, y limpia `Resolucion`, `CommitSolucion` y `ResueltoEl`.
- R14. Un ticket en categoría Hecho no admite cambios de título, descripción, tipo, prioridad, responsable ni etiquetas hasta que se reabra. Sí admite comentarios.
- R15. Un ticket lleva como máximo 8 etiquetas, sin repetir.
- R16. Un comentario tiene de 1 a 4.000 caracteres y su autor es un usuario activo.
- R17. Cada cambio de título, descripción, tipo, prioridad, estado, responsable o etiquetas agrega una entrada al historial con el autor y la fecha. Un cambio que deja el mismo valor no agrega nada.
- R18. Al cambiar de estado, el ticket queda al final de la columna de destino.

**Acceso**
- R19. Toda escritura identifica al usuario que actúa. Sin actor no hay escritura.
- R20. El actor es un usuario activo.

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
| `IRepositorioUsuarios` | Listar usuarios y buscar por alias o Id. |
| `IRepositorioProyectos` | Listar, buscar por clave con su flujo, guardar un proyecto y contar tickets por estado. |
| `IRepositorioTickets` | Buscar por clave (con y sin detalle), consultar con filtros y paginación, guardar. |

Servicios de caso de uso, también en el Dominio:

| Servicio | Casos de uso |
|---|---|
| `ServicioUsuarios` | Listar usuarios. |
| `ServicioProyectos` | Crear, listar, consultar y archivar proyectos. |
| `ServicioFlujo` | Agregar, renombrar, reordenar y eliminar estados; agregar y eliminar transiciones. |
| `ServicioTickets` | Crear, editar, asignar y etiquetar tickets; consultarlos con filtros. |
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

La API carga estos archivos en el primer arranque, si no hay proyectos. Las referencias usan alias, claves y nombres, nunca Ids.

- `usuarios.json`: lista de `{ alias, nombre, correo, tipo, activo }`.
- `proyectos.json`: lista de `{ clave, nombre, descripcion, lider, estados: [{ nombre, categoria, orden, esInicial }], transiciones: [{ nombre, origen, destino }] }`.
- `tickets.json`: lista de `{ proyecto, numero, tipo, titulo, descripcion, prioridad, estado, informante, responsable, etiquetas, creadoEl, resueltoEl, resolucion, commit, comentarios: [{ autor, texto, fecha }] }`. Las fechas van en UTC con formato ISO 8601.

El sembrador respeta el `numero` de cada ticket, deja `SiguienteNumero` en el mayor más uno y no pasa por las transiciones: carga el estado tal como viene. Si una semilla rompe una regla (alias inexistente, estado que no es del proyecto), la API no arranca y dice cuál.
