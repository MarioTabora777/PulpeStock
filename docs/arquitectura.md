# Arquitectura de PulpeStock

PulpeStock permite a la encargada de una pulpería registrar productos y conteos físicos cuando puede revisar las existencias. Conserva el historial por presentación y muestra cuáles llegaron al mínimo configurado. Esta documentación describe la implementación actual del proyecto de Ingeniería de Software II.

## Alcance y criterios de diseño

La aplicación administra el catálogo, su edición y estado activo, los conteos de unidades sueltas y paquetes de tamaños variables, los mínimos y los reportes CSV. Una presentación de una marca es un producto independiente. El código de barras es opcional y debe ser único cuando se registra. La portada es pública; el inventario requiere sesión y el rol `Encargada`, gestionados con ASP.NET Core Identity.

El inventario se expresa como observaciones tomadas en una fecha, no como un saldo actualizado después de cada venta. Las decisiones principales son [usar SQLite con EF Core](adr/ADR-001-persistencia.md) y [registrar conteos periódicos](adr/ADR-002-conteos-periodicos.md).

Los diagramas utilizan los niveles de contexto, contenedores y componentes del modelo C4. Se escriben con `flowchart` de Mermaid; los rótulos identifican personas, sistema, aplicación, almacén de datos y componentes. En C4, un contenedor representa una aplicación o un almacén de datos y no implica utilizar Docker.

## C4 nivel 1 contexto del sistema

```mermaid
flowchart LR
    encargada(["Encargada de la pulpería<br/>Persona que revisa las existencias"])
    visitante(["Visitante<br/>Persona sin sesión"])
    pulpestock["PulpeStock<br/>Sistema de inventario<br/>Catálogo, conteos, mínimos y reportes"]
    encargada -->|Registra productos y conteos; consulta reposición| pulpestock
    pulpestock -->|Muestra historial y permite descargar reportes| encargada
    visitante -->|Consulta la portada y el formulario de acceso| pulpestock
```

La encargada es la usuaria del sistema. Los clientes y proveedores de la pulpería no interactúan directamente con esta aplicación. No existe una integración operativa con ventas, facturación o pedidos a proveedores.

## C4 nivel 2 contenedores

```mermaid
flowchart LR
    encargada(["Encargada<br/>Persona"])
    subgraph sistema["PulpeStock · límite del sistema"]
        web["Aplicación web<br/>ASP.NET Core MVC · .NET 10<br/>Razor, CSS y JavaScript"]
        datos[("Almacén de datos<br/>SQLite · pulpestock.db<br/>Productos, conteos y paquetes")]
    end
    encargada -->|Envía formularios por HTTP desde el navegador| web
    web -->|Devuelve HTML y archivos CSV| encargada
    web -->|Lee y escribe mediante EF Core y el proveedor SQLite| datos
```

La aplicación web procesa formularios y genera las vistas en el servidor. El JavaScript de conteos ayuda a mostrar el cálculo al usuario; las validaciones del servidor siguen siendo necesarias. SQLite es una biblioteca embebida que accede a un archivo: el diagrama representa el almacén de datos, no un segundo servidor o proceso.

Para la ejecución local se utiliza la dirección del README, `http://localhost:5080`. El proceso web necesita acceso de escritura al archivo de la base de datos. `Program.cs` registra el contexto con `UseSqlite` y aplica las migraciones mediante `MigrateAsync` al iniciar. En el despliegue Docker, Render termina HTTPS y reenvía las solicitudes al puerto 10000 del contenedor. La guía de publicación distingue el almacenamiento temporal de la demo de una instalación persistente.

## C4 nivel 3 componentes de la aplicación web

```mermaid
flowchart TB
    navegador["Navegador de la encargada<br/>Cliente"]
    subgraph aplicacion["Aplicación web ASP.NET Core MVC"]
        controladores["Controladores MVC<br/>ProductosController, ReposicionController y ReportesController"]
        formularios["Modelos de formulario<br/>DatosProducto, RegistroConteo y ConfiguracionMinimo"]
        inventario["Reglas de inventario<br/>Producto, ConteoInventario y PaqueteContado"]
        consultas["Consultas de inventario y reposición<br/>ConsultaInventario y ConsultaReposicion"]
        reportes["Preparación de exportaciones<br/>ReportesCsv"]
        csv["Codificación y escape CSV<br/>ArchivoCsv"]
        contexto["Persistencia<br/>InventarioDbContext y migraciones EF Core"]
        vistas["Presentación<br/>Vistas Razor y recursos estáticos"]
        acceso["Acceso al inventario<br/>ASP.NET Core Identity, cookies y rol Encargada"]
    end
    sqlite[("Archivo SQLite<br/>pulpestock.db")]
    navegador -->|Solicitudes HTTP| controladores
    controladores -->|Requiere sesión para el inventario| acceso
    acceso -->|Persiste usuarios y roles| contexto
    controladores -->|Valida| formularios
    controladores -->|Aplica reglas| inventario
    controladores -->|Consulta| consultas
    controladores -->|Lee y guarda| contexto
    controladores -->|Exporta| reportes
    reportes -->|Codifica| csv
    controladores -->|Renderiza| vistas
    vistas -->|HTML, CSS y JavaScript| navegador
    contexto -->|Lee y escribe| sqlite
```

Estos componentes son clases y carpetas dentro de un único proyecto web, no servicios que se despliegan por separado. Los controladores coordinan las solicitudes. Los modelos de formulario y las entidades validan las entradas y los cálculos. Las consultas compartidas concentran reglas de lectura, como elegir el último conteo por fecha e identificador. `ReportesCsv` prepara las columnas y filas y `ArchivoCsv` resuelve el formato del archivo.

## Recorrido de un conteo

La encargada abre la ficha de un producto activo y envía un total directo o unidades sueltas con paquetes. `ProductosController` valida el formulario y los pares de cantidad y unidades por paquete. La entidad `ConteoInventario` calcula el total con comprobación de desbordamiento. `InventarioDbContext` guarda una nueva observación junto con su fecha UTC y el desglose de paquetes.

Por ejemplo, tres bolsas sueltas, un paquete de doce y otro de seis producen un conteo de veintiuna bolsas de esa misma presentación. Un conteo posterior de cero indica agotamiento observado; el registro anterior permanece en el historial. El reporte muestra las fechas en hora de Honduras.

La reposición compara el último conteo con el mínimo: incluye cantidades iguales o inferiores a ese umbral. Los productos sin conteo se distinguen de los que tienen un conteo de cero. Los productos inactivos conservan sus datos e historial, pero se excluyen de la reposición y requieren reactivación para registrar nuevos conteos.

## Evidencia en el código

| Responsabilidad | Archivo |
| --- | --- |
| Configuración MVC, SQLite, cultura y migraciones al iniciar | [`Program.cs`](../src/PulpeStock.Web/Program.cs) |
| Modelo relacional, índices y relación con paquetes | [`InventarioDbContext.cs`](../src/PulpeStock.Web/Datos/InventarioDbContext.cs) |
| Cálculo y conservación de cada conteo | [`ConteoInventario.cs`](../src/PulpeStock.Web/Inventario/ConteoInventario.cs) |
| Registro y validación de formularios de conteo | [`ProductosController.cs`](../src/PulpeStock.Web/Controllers/ProductosController.cs) |
| Proyección del último conteo | [`ConsultaInventario.cs`](../src/PulpeStock.Web/Datos/ConsultaInventario.cs) |
| Preparación de reportes CSV | [`ReportesCsv.cs`](../src/PulpeStock.Web/Reportes/ReportesCsv.cs) |
| Pruebas unitarias del cálculo | [`ConteoInventarioTests.cs`](../tests/PulpeStock.Tests/ConteoInventarioTests.cs) |
| Pruebas HTTP del flujo con SQLite en memoria | [`FlujoConteoTests.cs`](../tests/PulpeStock.Tests/FlujoConteoTests.cs) |

## Límites actuales y evolución

El último conteo puede dejar de representar las existencias actuales después de ventas o compras; su fecha debe acompañar la decisión de reposición. No se calculan ventas a partir de diferencias entre conteos. El sistema tampoco implementa registro de caja, pedidos automáticos ni sincronización sin conexión.

La publicación agrega autenticación con Identity, bloqueo de intentos y autorización por rol. Las credenciales iniciales se configuran fuera del repositorio. La demo gratuita en Render utiliza datos de ejemplo y puede perderlos al reiniciar; no se considera almacenamiento de producción. Antes de operar con datos reales se necesita persistencia duradera y una estrategia de respaldo y recuperación. Un respaldo de SQLite debe ser consistente; no se debe asumir que copiar el archivo durante una escritura es suficiente.

El service worker solo conserva recursos públicos y una pantalla de falta de conexión. El inventario privado y las solicitudes de escritura requieren red. Los detalles de operación y las cuatro URLs del entregable están en la [guía de publicación](publicacion.md).

Si se necesitan varias instancias web con muchas escrituras simultáneas, se debe reevaluar la persistencia del ADR-001. Si la encargada puede registrar ventas y entradas verificadas sin perjudicar la atención, un ADR posterior puede ampliar el enfoque de conteos del ADR-002.

## Referencias

- Simon Brown. [C4 System context diagram](https://c4model.com/diagrams/system-context) y [Container diagram](https://c4model.com/diagrams/container).
- Michael Nygard. [Documenting Architecture Decisions](https://cognitect.com/blog/2011/11/15/documenting-architecture-decisions).
