---
paths:
  - "src/Viamatica.Tickets.Web/**/*.css"
  - "src/Viamatica.Tickets.Web/**/*.razor"
---
# Estilos: identidad VIAMATICA

- Los colores se declaran una sola vez como variables en `wwwroot/app.css` y se usan con `var(...)`. Ningún color en hexadecimal fuera de ese bloque.

| Variable | Valor | Uso |
|---|---|---|
| `--navy` | `#1F3864` | Cabecera, títulos, tarjeta destacada |
| `--azul` | `#2F5496` | Enlaces, etiquetas de sección |
| `--cian` | `#3EBDF0` | Acento sobre fondo navy |
| `--cian-oscuro` | `#0C8ECB` | Botón principal, foco |
| `--gris` | `#F1F5FA` | Fondo de columnas y bloques |
| `--tarjeta` | `#FAFCFE` | Fondo de tarjetas |
| `--borde` | `#E3EAF3` | Bordes |
| `--texto` | `#262626` | Texto principal |
| `--texto-suave` | `#5A6472` | Texto secundario |

- Los colores de prioridad y de categoría de estado también son variables, y nunca son la única señal: van junto al texto («Alta», «Hecho»).
- Tipografía sin descargas externas: títulos `Cambria, Caladea, Georgia, serif`; cuerpo `Calibri, Carlito, "Segoe UI", Arial, sans-serif`.
- Tarjetas sobre fondo claro, cabecera en navy. Sin degradados, sin emojis, sin franjas de acento ni líneas bajo los títulos.
- Diseño adaptable desde el inicio: se escribe primero para celular y se amplía con `@media (min-width: ...)`. En celular el tablero muestra las columnas una debajo de otra.
- Texto con contraste mínimo de 4,5:1 y foco visible en todo control.
