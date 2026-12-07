# Usar SQLite con Entity Framework Core para el inventario

**Identificador:** ADR-001

**Estado:** Aceptada; implementada en el producto.

**Fecha de documentación:** 2026-12-06

## Contexto

PulpeStock administra productos, conteos físicos y paquetes para una pulpería familiar. La encargada necesita conservar el historial al cerrar la aplicación y volver a consultar cuándo se revisaron las existencias. Los datos tienen relaciones y restricciones: cada conteo pertenece a un producto y un código de barras registrado no debe repetirse.

El alcance inicial utiliza una aplicación web local con una carga reducida de escrituras. Administrar un servidor de base de datos independiente agregaría instalación, credenciales, mantenimiento y configuración a una operación pequeña. Guardar únicamente archivos JSON simplificaría la infraestructura, pero obligaría a resolver manualmente relaciones, restricciones y actualizaciones coherentes entre registros.

## Decisión

Usar SQLite como base de datos embebida y Entity Framework Core para mapear las entidades, consultar y guardar sus relaciones. La aplicación utiliza `InventarioDbContext` y una cadena de conexión a `pulpestock.db`, con claves foráneas habilitadas. Las migraciones se versionan junto al código y se aplican al iniciar mediante `MigrateAsync`.

Esta decisión mantiene un único proyecto ASP.NET Core MVC y evita incorporar PostgreSQL o SQL Server en el alcance local actual. No se eligió SQLite por una comparación de rendimiento medida, sino por la sencillez de operación y la correspondencia con el tamaño del problema.

## Consecuencias

La instalación inicial necesita menos componentes y no requiere configurar un servidor de base de datos independiente. Las relaciones entre productos, conteos y paquetes, junto con el índice único del código de barras, quedan expresadas en el modelo relacional. Las migraciones permiten incorporar campos conservando los datos existentes.

A cambio, SQLite no es la elección prevista para varias instancias web con un volumen elevado de escrituras simultáneas. El archivo necesita almacenamiento persistente y permisos adecuados. El uso de EF Core no elimina las diferencias entre motores; una migración futura a otro proveedor requerirá revisar esquema, consultas y comportamiento con pruebas.

El proyecto todavía necesita definir respaldos consistentes y ensayar su recuperación. Aplicar migraciones al iniciar es práctico para la ejecución local, pero exige revisar posibles cambios destructivos; un despliegue con varias instancias requeriría coordinar la actualización del esquema.

Para la encargada, el intercambio es favorable en el alcance actual: se reduce la infraestructura que debe mantenerse mientras se conserva el historial. La capacidad de crecimiento y la operación distribuida se revisarán cuando exista una necesidad real de concurrencia o despliegue que lo justifique.

## Evidencia

- [`Program.cs`](../../src/PulpeStock.Web/Program.cs): registro de `InventarioDbContext`, `UseSqlite` y `MigrateAsync`.
- [`appsettings.json`](../../src/PulpeStock.Web/appsettings.json): conexión `Inventario` con archivo SQLite y claves foráneas.
- [`InventarioDbContext.cs`](../../src/PulpeStock.Web/Datos/InventarioDbContext.cs): entidades, relaciones e índices.
- [`Migraciones`](../../src/PulpeStock.Web/Datos/Migraciones): evolución versionada del esquema.
