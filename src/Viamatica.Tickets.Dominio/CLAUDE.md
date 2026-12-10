# Viamatica.Tickets.Dominio

- IMPORTANTE: este proyecto no referencia EF Core, ASP.NET ni `HttpClient`; el csproj queda sin `PackageReference`. Lo que necesite persistencia o red se pide a través de un puerto.
- Los puertos son interfaces del dominio llamadas `I<Concepto>`, por ejemplo `IRepositorioTickets`. Cada puerto expone solo lo que usa su caso de uso; no hay repositorios genéricos.
- Las entidades validan sus propias reglas en sus métodos (`Ticket.CambiarEstado`, `Proyecto.AgregarTransicion`), no en quien las llama. Los servicios cargan, llaman a la entidad y guardan.
- Todo cambio a un ticket pasa por un método de `Ticket` que registra su `CambioTicket` en el historial. No asignes propiedades de un ticket desde fuera.
- La fecha y quien actúa llegan como parámetros (`DateTime fecha`, `Actor actor`); no uses `DateTime.Now` ni `DateTime.UtcNow` aquí.
- Las acciones solo para administradores llaman a `actor.ExigirAdministrador()`.
- Una regla rota se lanza como `ErrorDominio` con un mensaje en español que el usuario pueda leer tal cual. Lo que no existe se lanza como `NoEncontrado`.
- Los DTO de entrada y salida de la API viven en `Contratos.cs` como `record`.
- Las propiedades de entidad se declaran `{ get; set; }` con valor por defecto `""` o `[]`.
- Sprints y backlog son la siguiente fase: no los implementes, y no cierres los puntos de extensión descritos en `docs/modelo-de-dominio.md`.
