# Contrato de la API

Base: `http://localhost:5180/api`. JSON en UTF-8, propiedades en camelCase, enumeraciones como texto (`"Alta"`, `"EnCurso"`), fechas en UTC con formato ISO 8601. La descripción OpenAPI se publica en `/openapi/v1.json`.

Las rutas usan la clave del proyecto (`VIA`) y la clave del ticket (`VIA-12`), sin distinguir mayúsculas. Los Ids internos no salen en las rutas.

## 1. Quién actúa

Toda llamada lleva un token en la cabecera `Authorization: Bearer <token>`. La única ruta sin token es `POST /acceso/ingresar`.

| Token | Cómo se obtiene | Para qué |
|---|---|---|
| De sesión | `POST /acceso/ingresar` con alias y clave. Vence a las 12 horas. | La web. |
| Personal | `POST /yo/tokens`, ya con una sesión abierta. No vence; su dueño lo revoca. | Integraciones, como un servidor MCP. |

Los dos se usan igual. Lo que haga un token queda a nombre de su dueño, y el nombre del token queda como `via` en el historial y en los comentarios («Sesión web», «MCP en Claude Code»).

El token en claro solo aparece en la respuesta que lo crea. La API guarda su hash y no puede volver a mostrarlo. Un token nunca se escribe en un log, en un mensaje de error ni en la URL.

## 2. Errores

| Código | Cuándo | Cuerpo |
|---|---|---|
| 400 | Se rompe una regla de negocio (`ErrorDominio`) o la solicitud no se puede leer | `{ "mensaje": "..." }` |
| 401 | `NoAutenticado`: falta el token, no es válido, venció o fue revocado; o el alias y la clave no coinciden | `{ "mensaje": "..." }` |
| 403 | `NoAutorizado`: el token es válido pero la acción es solo para administradores | `{ "mensaje": "..." }` |
| 404 | No existe el proyecto, ticket, estado, transición, token o usuario (`NoEncontrado`) | `{ "mensaje": "..." }` |

El mensaje va en español y se puede mostrar tal cual a una persona o devolver tal cual a un agente.

Si dos escrituras cambian el mismo ticket a la vez, entra la primera y la segunda responde 400 con el aviso de que el ticket cambió. Los comentarios simultáneos entran todos.

Una solicitud que no se puede leer responde 400: JSON mal formado, un campo obligatorio ausente, o un valor de enumeración que no existe (las enumeraciones no se aceptan como número). Todos los campos del cuerpo son obligatorios salvo los que la tabla de rutas marca como opcionales; un campo obligatorio que admite `null` se envía como `null`.

## 3. Rutas

### Acceso y perfil
| Método y ruta | Qué hace |
|---|---|
| `POST /acceso/ingresar` | Cuerpo: `alias`, `clave`. Devuelve `token`, `expiraEl` y `usuario` (`alias`, `nombre`, `esAdministrador`). Sin token. |
| `POST /acceso/salir` | Revoca el token de sesión con el que se llama. Responde 204; con un token personal, 400. |
| `GET /yo` | Devuelve el usuario dueño del token: `alias`, `nombre`, `correo`, `esAdministrador`. |
| `PUT /yo/clave` | Cambia la propia clave. Cuerpo: `claveActual`, `claveNueva`. Responde 204. |
| `GET /yo/tickets` | «Mis tickets»: los asignados a quien llama que no están en categoría Hecho, en el orden de la regla R27. Lista de tickets resumidos. |
| `GET /yo/tokens` | Lista los tokens personales vigentes de quien llama: `id`, `nombre`, `prefijo`, `creadoEl`, `ultimoUsoEl`. |
| `POST /yo/tokens` | Crea un token personal; solo con un token de sesión (con uno personal, 400). Cuerpo: `nombre`. Devuelve 201 con `id`, `nombre`, `prefijo` y el `token` en claro, una sola vez. |
| `DELETE /yo/tokens/{id}` | Revoca un token personal propio. Responde 204. |

### Usuarios
| Método y ruta | Qué hace |
|---|---|
| `GET /usuarios` | Lista los usuarios activos: `alias`, `nombre`, `correo`, `esAdministrador`. Con `?inactivos=true`, solo para administradores, incluye los inactivos y agrega `activo`. |
| `POST /usuarios` | Administrador. Crea un usuario. Cuerpo: `alias`, `nombre`, `correo`, `claveInicial`, `esAdministrador`. Devuelve 201. |
| `PUT /usuarios/{alias}/clave` | Administrador. Restablece la clave. Cuerpo: `claveNueva`. Revoca los tokens de sesión de ese usuario. Responde 204. |
| `PUT /usuarios/{alias}/activo` | Administrador. Activa o desactiva. Cuerpo: `activo`. Desactivar revoca todos sus tokens. Responde 204. |

### Proyectos y flujo
| Método y ruta | Qué hace |
|---|---|
| `GET /proyectos` | Lista los proyectos con el conteo de tickets por categoría de estado. |
| `POST /proyectos` | Administrador. Crea un proyecto con el flujo por defecto. Cuerpo: `clave`, `nombre`, `descripcion` (admite `null`), `lider` (alias). Devuelve 201 con el proyecto. |
| `GET /proyectos/{clave}` | Devuelve el proyecto. |
| `POST /proyectos/{clave}/archivar` | Administrador. Archiva el proyecto. |
| `GET /proyectos/{clave}/flujo` | Devuelve los estados y las transiciones. |
| `POST /proyectos/{clave}/estados` | Administrador. Agrega un estado. Cuerpo: `nombre`, `categoria`. |
| `PUT /proyectos/{clave}/estados/{estadoId}` | Administrador. Renombra, cambia la categoría o reordena. Cuerpo: `nombre`, `categoria`, `orden`. |
| `DELETE /proyectos/{clave}/estados/{estadoId}` | Administrador. Elimina el estado (regla R5). |
| `POST /proyectos/{clave}/transiciones` | Administrador. Agrega una transición. Cuerpo: `nombre`, `origen`, `destino` (nombres de estado). |
| `DELETE /proyectos/{clave}/transiciones/{transicionId}` | Administrador. Elimina la transición. |
| `GET /proyectos/{clave}/tablero` | Devuelve las columnas en orden, cada una con sus tickets resumidos ordenados por `orden`. Acepta `responsable`, `tipo`, `prioridad` y `etiqueta`. |

### Tickets
| Método y ruta | Qué hace |
|---|---|
| `GET /tickets` | Consulta paginada. Filtros: `proyecto`, `estado`, `categoria`, `tipo`, `prioridad`, `responsable` (alias, `yo` o `ninguno`), `etiqueta`, `texto` (busca en clave, título y descripción). Paginación: `pagina` (desde 1) y `tamano` (20 por defecto, 100 como máximo). Orden: los actualizados más recientes primero. |
| `POST /tickets` | Crea un ticket. Cuerpo: `proyecto`, `tipo`, `titulo`, `descripcion`, `prioridad` (opcional), `etiquetas` (opcional), `responsable` (opcional: alias o `yo`). Devuelve 201 con el detalle. |
| `GET /tickets/{clave}` | Detalle: campos, etiquetas, comentarios, historial y `transicionesDisponibles`. |
| `PATCH /tickets/{clave}` | Edita `titulo`, `descripcion`, `tipo`, `prioridad` o `etiquetas` (todos opcionales). Solo cambia los campos que llegan. |
| `PUT /tickets/{clave}/responsable` | Asigna o quita al responsable. Cuerpo: `responsable` (alias, `yo` o `null`). |
| `GET /tickets/{clave}/transiciones` | Lista las transiciones disponibles desde el estado actual. |
| `POST /tickets/{clave}/transiciones` | Ejecuta una transición. Cuerpo: `estadoDestino` (nombre), y según el caso `resolucion`, `commit` o `motivo` (opcionales; reglas R12 y R13). |
| `POST /tickets/{clave}/comentarios` | Agrega un comentario. Cuerpo: `texto`. |
| `GET /tickets/{clave}/historial` | Devuelve el historial, del más reciente al más antiguo. |

## 4. Formas de respuesta

Las escrituras sobre un ticket (`PATCH`, `PUT` y `POST`) devuelven el ticket en detalle; las del flujo, el flujo completo (`estados` y `transiciones`); `archivar`, el proyecto.

La búsqueda por `texto` no distingue mayúsculas, pero sí tildes. En SQLite, además, una mayúscula con tilde no iguala a su minúscula.

Los nombres exactos de los `record` están en `Contratos.cs`. Las formas son estas:

- **Ticket resumido** (listas y tablero): `clave`, `tipo`, `titulo`, `prioridad`, `estado`, `categoria`, `responsable` (alias y nombre, o `null`), `etiquetas`, `orden`, `actualizadoEl`.
- **Ticket en detalle**: lo anterior más `proyecto`, `descripcion`, `informante`, `creadoEl`, `resueltoEl`, `resolucion`, `commitSolucion`, `comentarios`, `historial` y `transicionesDisponibles`.
- **Transición disponible**: `nombre`, `estadoDestino`, `categoriaDestino`, `exigeResolucion`, `exigeMotivo`. Con esto la web y un agente saben qué pedir antes de ejecutar.
- **Página de tickets**: `elementos`, `pagina`, `tamano`, `total`.
- **Comentario y cambio de historial**: incluyen `autor` (alias y nombre), `via` y `fecha`.

Las respuestas nombran a las personas por alias y nombre, y a los estados por nombre. Un consumidor no necesita conocer Ids, salvo los de estado, transición y token al administrarlos. Ninguna respuesta incluye hashes de claves ni de tokens.

## 5. Preparada para MCP

El servidor MCP está en `src/Viamatica.Tickets.Mcp` y se construyó siguiendo `plan/02-construir-mcp-tickets.md`. Cada persona lo configura con su token personal, así que el agente actúa a nombre de ella. Cada herramienta es una llamada:

| Herramienta | Llamada |
|---|---|
| `mis_tickets` | `GET /yo/tickets` |
| `buscar_tickets` | `GET /tickets` con filtros |
| `ver_ticket` | `GET /tickets/{clave}` |
| `crear_ticket` | `POST /tickets` |
| `comentar_ticket` | `POST /tickets/{clave}/comentarios` |
| `tomar_ticket` | `PUT /tickets/{clave}/responsable` con `yo` |
| `cambiar_estado` | `POST /tickets/{clave}/transiciones` |

Cuatro decisiones de este contrato existen por esa integración: los tokens personales, las claves legibles en las rutas, los mensajes de error que explican la regla rota y `transicionesDisponibles` en el detalle. Un agente que recibe «Pasar a Hecho exige una nota de resolución de al menos 10 caracteres» puede corregir su llamada sin ayuda.
