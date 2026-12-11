LEARN-CAP-33FEE1B7


# PulpeStock

PulpeStock registra conteos físicos de inventario para una pulpería familiar. La propietaria puede revisar productos al cierre o cuando tenga tiempo, y consultar cuánto contó y en qué fecha.

## Primer avance

- Registrar productos por nombre, marca y presentación, con código de barras opcional.
- Guardar un conteo directo o sumar unidades sueltas y paquetes cerrados de distintos tamaños.
- Consultar el último conteo y su historial por producto. El conteo de cero indica que el producto estaba agotado cuando se revisó.

Para probar la conversión, registrá una marca de azúcar en bolsa de una libra. Ingresá tres unidades sueltas, un paquete de doce y otro de seis. El total debe ser de 21 unidades. Registrá después un conteo de cero y revisá que ambos queden en el historial.

## Ejecutar en local

Se necesita el SDK de .NET 10. Desde la raíz del repositorio:

```bash
dotnet run --project src/PulpeStock.Web --urls http://localhost:5080
```

Abrí [PulpeStock](http://localhost:5080). La aplicación crea y actualiza la base local `pulpestock.db` mediante migraciones. Los conteos se almacenan en ese archivo.

La portada es pública. Para habilitar una cuenta local, ejecutá desde PowerShell antes de iniciar:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:Acceso__CorreoInicial = Read-Host 'Correo inicial'
$env:Acceso__ClaveInicial = [System.Net.NetworkCredential]::new('', (Read-Host 'Contraseña inicial' -AsSecureString)).Password
dotnet run --project src/PulpeStock.Web --urls http://localhost:5080
```

La contraseña inicial debe tener al menos doce caracteres, mayúsculas, minúsculas, un número y un símbolo. La cuenta se crea una vez y obtiene el rol `Encargada`; la contraseña se almacena mediante ASP.NET Core Identity. Entrá por `/login` y accedé al inventario desde `/admin`. Cambiar las variables iniciales no restablece la contraseña de una cuenta existente.

## Pruebas

```bash
dotnet test PulpeStock.sln
```

Las pruebas unitarias cubren el cálculo de cantidades. Las pruebas de integración envían los formularios y verifican el historial usando SQLite en memoria. GitHub Actions compila y ejecuta las pruebas en cada pull request y en los cambios que llegan a `main`.

Para generar el [informe de cobertura](coverage/lcov.info), ejecutá `./scripts/medir-cobertura.ps1` desde PowerShell. La [guía de calidad](docs/calidad.md) explica el alcance de la medición y la configuración de SonarQube Cloud en GitHub Actions. El análisis remoto requiere crear el proyecto público y configurar sus variables y secreto.

## Estructura

- `src/PulpeStock.Web` contiene la aplicación ASP.NET Core MVC, las reglas de conteo y la persistencia con EF Core.
- `tests/PulpeStock.Tests` contiene las pruebas unitarias y de integración.
- `.github/workflows/ci.yml` define la compilación y las pruebas en GitHub Actions.

## Flujo de contribución

Cada avance se desarrolla en una rama creada desde `origin/main` actualizado y se integra mediante un pull request. La [guía de contribución](CONTRIBUTING.md) describe los nombres de ramas y commits, las comprobaciones y las opciones de integración. Al abrir un PR se carga una plantilla para documentar el problema, los cambios y los resultados de validación.

## Mínimos y reposición

Desde la ficha de un producto, abrí **Configurar mínimo** e ingresá la cantidad de unidades que indica que hace falta reponer. Dejá el campo vacío para desactivar el aviso.

La opción **Reposición** muestra los productos cuyo último conteo es igual o menor a su mínimo. Por ejemplo, un mínimo de tres bolsas incluye conteos de tres, dos, una o cero bolsas. La fecha permite ver cuándo se verificó la cantidad. Los productos con mínimo que todavía requieren su primer conteo aparecen como pendientes de contar.

Al iniciar, la aplicación actualiza las bases existentes con la nueva columna de mínimo. Los conteos anteriores siguen disponibles.

## Consulta de reportes

Desde **Reportes** podés consultar el último conteo de cada producto, con su marca, presentación y fecha. El selector permite consultar un producto específico. Los productos que todavía requieren una primera revisión muestran **Sin conteo**.

En **Historial de conteos** podés combinar el producto con las fechas Desde y Hasta. Las fechas incluyen el día completo en hora de Honduras. Podés dejar una fecha vacía para consultar desde el inicio o hasta el final del historial, o dejar ambas vacías para ver todos los conteos. Los resultados se ordenan del más reciente al más antiguo.

Los filtros se aplican al pulsar **Consultar**. **Limpiar filtros** vuelve a la consulta completa.

## Exportación de reportes

Los reportes de inventario, historial y reposición permiten **Descargar CSV** con los filtros que estén seleccionados en el formulario. El archivo incluye encabezados y se guarda en UTF-8 para conservar las tildes al abrirlo en Excel. Los campos con apariencia de fórmula se exportan como texto.

Desde **Reportes**, abrí **Reporte de reposición** para consultar los productos que llegaron a su mínimo y los que aún están pendientes de contar. Podés filtrar por producto. El CSV incluye la marca, presentación, último conteo, mínimo, fecha y estado. Cuando falta un conteo, la cantidad y la fecha quedan vacías y el estado indica que está pendiente.

Si una consulta no tiene resultados, la descarga contiene únicamente los encabezados. Los filtros inválidos deben corregirse antes de descargar.

## Mantenimiento de productos

Desde la ficha de cada producto, **Editar producto** permite corregir nombre, marca, presentación y código de barras. El código es opcional y debe ser único, incluso si pertenece a un producto inactivo. La edición conserva el identificador del producto, su mínimo y todos sus conteos.

**Desactivar producto** lo retira del listado de activos y de la reposición. Su ficha y el historial siguen disponibles. En **Productos**, el filtro de estado permite consultar activos, inactivos o todos.

Para volver a registrar conteos de un producto inactivo, abrí su ficha y elegí **Reactivar producto**. La reactivación recupera el mismo producto con su mínimo e historial. Los reportes de inventario e historial permiten seguir consultando los productos inactivos.

La migración de este avance deja activos los productos existentes y conserva sus datos.

## Arquitectura y decisiones

El [documento de arquitectura](docs/arquitectura.md) presenta las vistas C4 de contexto, contenedores y componentes en Mermaid, con referencias al código. Las decisiones se documentan en [ADR-001: usar SQLite con Entity Framework Core](docs/adr/ADR-001-persistencia.md) y [ADR-002: registrar conteos físicos periódicos](docs/adr/ADR-002-conteos-periodicos.md), incluyendo su contexto y consecuencias.

## Publicación HTTPS

La [guía de publicación](docs/publicacion.md) explica el despliegue Docker en Render, los secretos de la cuenta inicial y las cuatro URLs del entregable. El Blueprint propone una instancia gratuita de demostración cuyo almacenamiento local es temporal; no debe utilizarse para conservar el inventario real.

La aplicación incluye login con bloqueo de intentos, autorización del inventario, healthcheck JSON, encabezados de seguridad, metadatos públicos y una PWA con caché limitada a recursos públicos. La captura y sincronización de conteos sin conexión todavía no están implementadas.

## Presentación del producto

La [presentación HTML](src/PulpeStock.Web/wwwroot/presentacion.html) reúne el problema, la solución, las funcionalidades, la arquitectura, las tecnologías, el manual de uso, el cliente y el autor. Incluye tres diagramas SVG y todos sus estilos en un único archivo, sin dependencias externas. Puede abrirse directamente desde el disco o consultarse en `/presentacion.html` al iniciar la aplicación. La portada enlaza a ella desde **Conocer PulpeStock**.

Tras integrar y desplegar este cambio, la URL pública será `https://pulpestock-demo.onrender.com/presentacion.html`. La política de seguridad autoriza su bloque CSS mediante un hash limitado a esa ruta. Si se modifica el contenido del bloque `<style>`, hay que actualizar el hash en `CabecerasSeguridad.cs`; la prueba de publicación comprueba que ambos coincidan.

## Modelo de datos exportado

El [esquema JSON](docs/db-export.json) contiene las tablas, filas, columnas, llaves e índices de una base local de demostración del proyecto. La [documentación de la exportación](docs/modelo-datos.md) explica el origen, el alcance y cómo regenerarlo desde un archivo SQLite o descargarlo desde el panel privado. Las políticas RLS se informan vacías porque SQLite no las implementa; el control de acceso por rol se aplica en los endpoints de la aplicación.
