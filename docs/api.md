# Contrato de la API

Base: `http://localhost:5180/api`. JSON en UTF-8, propiedades en camelCase, enumeraciones como texto (`"Alta"`, `"EnCurso"`), fechas en UTC con formato ISO 8601. La descripción OpenAPI se publica en `/openapi/v1.json`.

Las rutas usan la clave del proyecto (`VIA`) y la clave del ticket (`VIA-12`), sin distinguir mayúsculas. Los Ids internos no salen en las rutas.

## 1. Quién actúa

No hay inicio de sesión. Las lecturas (`GET`) son abiertas. Toda escritura identifica al actor con una de estas cabeceras:

| Cabecera | Quién la usa | Cómo se resuelve |
|---|---|---|
| `X-Api-Key: <clave>` | Integraciones, como un servidor MCP | La clave se busca en `Integraciones:Claves` y da el alias de un usuario de tipo Integracion. |
| `X-Usuario: <alias>` | La web (selector «Actuar como») | Se acepta solo si `Acceso:PermitirCabeceraUsuario` es `true`. Es una comodidad de demostración. |

Si llegan las dos, manda `X-Api-Key`, aunque la clave no sirva. La clave debe corresponder a un usuario activo de tipo Integracion. Una escritura sin actor válido responde 401.

Configuración (las claves van en user-secrets, nunca en `appsettings.json`):

```powershell
dotnet user-secrets set "Integraciones:Claves:claude" "<clave larga y aleatoria>" --project src/Viamatica.Tickets.Api
```

`Integraciones:Claves:<alias>` asocia una clave con el alias de un usuario de tipo Integracion. `Acceso:PermitirCabeceraUsuario` viene en `true` en `appsettings.json`; en una instalación compartida se pone en `false`.

## 2. Errores

| Código | Cuándo | Cuerpo |
|---|---|---|
| 400 | Se rompe una regla de negocio (`ErrorDominio`) o la solicitud no se puede leer | `{ "mensaje": "..." }` |
| 401 | Escritura sin actor válido (`ActorNoValido`): falta la cabecera, el usuario no existe o está inactivo, o la clave de API no corresponde a una integración | `{ "mensaje": "..." }` |
| 404 | No existe el proyecto, ticket, estado, transición o usuario (`NoEncontrado`) | `{ "mensaje": "..." }` |

El mensaje va en español y se puede mostrar tal cual a una persona o devolver tal cual a un agente.

Si dos escrituras cambian el mismo ticket a la vez, entra la primera y la segunda responde 400 con el aviso de que el ticket cambió. Los comentarios simultáneos entran todos.

Una solicitud que no se puede leer responde 400: JSON mal formado, un campo obligatorio ausente, o un valor de enumeración que no existe (las enumeraciones no se aceptan como número). Todos los campos del cuerpo son obligatorios salvo los que la tabla de rutas marca como opcionales; un campo obligatorio que admite `null` se envía como `null`.

## 3. Rutas

### Usuarios
| Método y ruta | Qué hace |
|---|---|
| `GET /usuarios` | Lista los usuarios activos. |

### Proyectos y flujo
| Método y ruta | Qué hace |
|---|---|
| `GET /proyectos` | Lista los proyectos con el conteo de tickets por categoría de estado. |
| `POST /proyectos` | Crea un proyecto con el flujo por defecto. Cuerpo: `clave`, `nombre`, `descripcion` (admite `null`), `lider` (alias). Devuelve 201 con el proyecto. |
| `GET /proyectos/{clave}` | Devuelve el proyecto. |
| `POST /proyectos/{clave}/archivar` | Archiva el proyecto. |
| `GET /proyectos/{clave}/flujo` | Devuelve los estados y las transiciones. |
| `POST /proyectos/{clave}/estados` | Agrega un estado. Cuerpo: `nombre`, `categoria`. |
| `PUT /proyectos/{clave}/estados/{estadoId}` | Renombra, cambia la categoría o reordena. Cuerpo: `nombre`, `categoria`, `orden`. |
| `DELETE /proyectos/{clave}/estados/{estadoId}` | Elimina el estado (regla R5). |
| `POST /proyectos/{clave}/transiciones` | Agrega una transición. Cuerpo: `nombre`, `origen`, `destino` (nombres de estado). |
| `DELETE /proyectos/{clave}/transiciones/{transicionId}` | Elimina la transición. |
| `GET /proyectos/{clave}/tablero` | Devuelve las columnas en orden, cada una con sus tickets resumidos ordenados por `orden`. Acepta `responsable`, `tipo`, `prioridad` y `etiqueta`. |

### Tickets
| Método y ruta | Qué hace |
|---|---|
| `GET /tickets` | Consulta paginada. Filtros: `proyecto`, `estado`, `categoria`, `tipo`, `prioridad`, `responsable` (alias, o `ninguno`), `etiqueta`, `texto` (busca en clave, título y descripción). Paginación: `pagina` (desde 1) y `tamano` (20 por defecto, 100 como máximo). Orden: los actualizados más recientes primero. |
| `POST /tickets` | Crea un ticket. Cuerpo: `proyecto`, `tipo`, `titulo`, `descripcion`, `prioridad` (opcional), `etiquetas` (opcional). Devuelve 201 con el detalle. |
| `GET /tickets/{clave}` | Detalle: campos, etiquetas, comentarios, historial y `transicionesDisponibles`. |
| `PATCH /tickets/{clave}` | Edita `titulo`, `descripcion`, `tipo`, `prioridad` o `etiquetas` (todos opcionales). Solo cambia los campos que llegan. |
| `PUT /tickets/{clave}/responsable` | Asigna o quita al responsable. Cuerpo: `responsable` (alias o `null`). |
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

Las respuestas nombran a las personas por alias y nombre, y a los estados por nombre. Un consumidor no necesita conocer Ids, salvo los de estado y transición al editar el flujo.

## 5. Preparada para MCP

El servidor MCP se construye en el siguiente taller, fuera de este alcance. La API queda lista para que cada herramienta sea una llamada:

| Herramienta posible | Llamada |
|---|---|
| `listar_tickets` | `GET /tickets` con filtros |
| `ver_ticket` | `GET /tickets/{clave}` |
| `crear_ticket` | `POST /tickets` |
| `comentar_ticket` | `POST /tickets/{clave}/comentarios` |
| `tomar_ticket` | `PUT /tickets/{clave}/responsable` |
| `cambiar_estado` | `POST /tickets/{clave}/transiciones` |

Tres decisiones de este contrato existen por esa integración: las claves legibles en las rutas, los mensajes de error que explican la regla rota y `transicionesDisponibles` en el detalle. Un agente que recibe «Pasar a Hecho exige una nota de resolución de al menos 10 caracteres» puede corregir su llamada sin ayuda.
