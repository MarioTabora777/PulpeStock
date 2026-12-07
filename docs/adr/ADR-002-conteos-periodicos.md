# Registrar conteos físicos periódicos por producto

**Identificador:** ADR-002

**Estado:** Aceptada; implementada en el producto.

**Fecha de documentación:** 2026-12-06

## Contexto

La pulpería atiende clientes de forma continua: se entregan productos, se cobra y se continúa con la siguiente persona. Registrar cada venta durante ese recorrido agregaría una tarea que la encargada no puede garantizar. Las revisiones actuales se realizan manualmente, al cierre o cuando hay tiempo, y la decisión de compra depende de la experiencia con cada producto.

Las bolsas prearmadas se cuentan por marca y presentación. Pueden existir paquetes cerrados con distintas cantidades, por lo que no conviene imponer un tamaño único de compra ni crear entidades específicas para arroz, azúcar u otro producto.

## Decisión

Registrar observaciones físicas de existencias por producto, con fecha UTC, total y desglose de unidades sueltas y paquetes. La persona puede ingresar un total directo o sumar paquetes de tamaño variable. El total de cada conteo se valida en el servidor y se conserva como un nuevo registro en el historial.

Utilizar el último conteo para mostrar la cantidad observada y compararla con el mínimo opcional del producto. Ordenar por fecha y, cuando coincidan las fechas, por identificador. Tratar cero como una cantidad válida y distinguirlo de la ausencia de conteos. Mantener la fecha visible para que la encargada pueda juzgar si la observación sigue siendo útil.

## Consecuencias

La encargada puede registrar inventario durante una revisión sin detenerse después de cada venta. El desglose admite varios tamaños de paquete y conserva qué se contó. El historial permite revisar observaciones anteriores sin sobrescribirlas, y el mínimo configurable representa la experiencia de reposición para cada presentación.

Se sacrifica la actualización continua de existencias. Después de una venta, una compra o una pérdida, el último conteo puede quedar desactualizado y la lista de reposición requiere criterio humano. La diferencia entre dos conteos no identifica ventas, porque también puede incluir entradas y ajustes no registrados. Por lo tanto, el sistema no ofrece demanda histórica, ingresos ni predicción de ventas a partir de estos datos.

El cliente obtiene una herramienta compatible con su forma de atender. Si en el futuro se incorporan movimientos de entrada y salida, deberán conciliarse con los conteos y documentarse como una ampliación del diseño, conservando la distinción entre una observación física y un saldo calculado.

## Evidencia

- [`ConteoInventario.cs`](../../src/PulpeStock.Web/Inventario/ConteoInventario.cs): fecha, total y paquetes de una observación.
- [`RegistroConteo.cs`](../../src/PulpeStock.Web/Models/RegistroConteo.cs): validación del formulario de conteo.
- [`ConsultaInventario.cs`](../../src/PulpeStock.Web/Datos/ConsultaInventario.cs): selección del último conteo.
- [`ConsultaReposicion.cs`](../../src/PulpeStock.Web/Reportes/ConsultaReposicion.cs): comparación con el mínimo y separación de pendientes de conteo.
- [`FlujoConteoTests.cs`](../../tests/PulpeStock.Tests/FlujoConteoTests.cs): historial por marca, cero y validación de formularios.
