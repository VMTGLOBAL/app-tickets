---
paths:
  - "tests/**"
---
# Pruebas

- Una clase `<Unidad>Pruebas` por cada clase probada (`TicketPruebas`, `ServicioTransicionesPruebas`).
- El nombre del método enuncia la regla en español separada por guiones bajos (`Pasar_a_un_estado_Hecho_exige_nota_de_resolucion`).
- Para el mismo caso con varios valores, usa `[Theory]` con `[InlineData]`, no varios `[Fact]` copiados.
- Usa solo `Assert` de xUnit; no hay Moq ni FluentAssertions en el proyecto.
- Las pruebas ejercitan el Dominio sin base de datos ni HTTP. Cada puerto tiene su doble `Repositorio<Concepto>EnMemoria` en este proyecto.
- Cada regla de `docs/modelo-de-dominio.md` tiene al menos una prueba que la cumple y una que la rompe.
- Una prueba de un error comprueba también el mensaje de `ErrorDominio`, porque es lo que lee el usuario.
- Las fechas de las pruebas son valores fijos; no uses `DateTime.UtcNow`.
