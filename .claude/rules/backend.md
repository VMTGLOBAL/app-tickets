---
paths:
  - "src/Viamatica.Tickets.Api/**/*.cs"
  - "src/Viamatica.Tickets.Dominio/**/*.cs"
---
# Backend: código limpio y SOLID

- Una responsabilidad por clase: un servicio por caso de uso o por grupo corto de casos de uso del mismo agregado (`ServicioTransiciones`, `ServicioComentarios`). El endpoint solo traduce HTTP y llama al servicio.
- Abierto a extensión: un tipo de ticket, una prioridad o un estado nuevo no debe obligar a tocar un `switch` repartido por el código. Los estados y las transiciones son datos del proyecto, no constantes.
- Sustitución: cada puerto tiene su adaptador de EF Core y su doble en memoria en las pruebas, y los dos cumplen el mismo contrato.
- Interfaces pequeñas: un puerto expone solo los métodos que usa su caso de uso. Si un servicio necesita dos métodos de un puerto de diez, divide el puerto.
- Inversión de dependencias: las dependencias llegan por el constructor y su tipo es una interfaz del Dominio, no una clase concreta ni `TicketsDbContext`.
- No hagas `new` de un servicio dentro de otro servicio; recibe lo que necesita por constructor. Los cálculos `static` puros del Dominio están exentos.
- Una regla de negocio rota se lanza como `ErrorDominio` con un mensaje en español para el usuario; lo que no existe, como `NoEncontrado`. El filtro de `/api` los convierte en 400 y 404.
- Métodos de 30 líneas como máximo; si crecen, extrae métodos privados que nombren la regla.
- Todo método asíncrono termina en `Async` y devuelve `Task`; no uses `.Result` ni `.Wait()`.
