# Viamatica.Tickets.Web (Blazor Server)

- Cada página hereda de `PaginaBase` (`@inherits PaginaBase`) y carga sus datos sobrescribiendo `CargarAsync`, no `OnInitializedAsync`.
- Las acciones que llaman a la API van dentro de `Ejecutar(...)` de `PaginaBase`, que deja el `ErrorApi` en `Error`; no escribas try/catch propio.
- La API se llama solo con métodos de `ApiCliente` (inyectado como `Api`); no inyectes `HttpClient` en componentes.
- Sin prerenderizado: `Routes` y `HeadOutlet` usan `new InteractiveServerRenderMode(prerender: false)`.
- La sesión (token, usuario y vencimiento) vive en `SesionActual` (Scoped) y se guarda en `ProtectedLocalStorage`. `ApiCliente` envía `Authorization: Bearer` en todas las llamadas; las páginas no arman cabeceras. El token nunca va en una URL ni en un log.
- `PaginaBase` restaura la sesión antes de cargar y lleva a `/ingresar` si no hay sesión o la API responde 401. Una página pública lo dice sobrescribiendo `EsPublica`; solo `/ingresar` lo es.
- Usa como modelo de vista los `record` de `Contratos.cs` que devuelve `ApiCliente`; no crees clases de vista paralelas.
- Fechas y textos de enumeraciones se muestran con `Formato.Fecha`, `Formato.FechaHora` y `Formato.Texto(...)`, no con `ToString()` directo.
- La web no decide reglas: qué transiciones tiene un ticket lo dice la API (`TransicionesDisponibles`). Un botón desactivado es comodidad; la validación está en el servidor.
- Un componente que se repite en dos páginas va a `Components/Compartido/`. Los estilos propios de un componente van en su `.razor.css`.
- Accesibilidad: cada control con su `<label>`, botones con texto o `aria-label`, y toda acción del tablero disponible también con teclado (el arrastre es un atajo, no la única vía).
- Diseño: sigue `.claude/rules/estilos.md`.
