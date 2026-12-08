# Exportación del modelo de datos

[`db-export.json`](db-export.json) contiene una lectura del esquema físico de SQLite y de los recuentos existentes al generar el archivo. El exportador consulta `sqlite_schema`, `pragma_table_info`, `pragma_index_list` y `pragma_foreign_key_list`; no copia un listado de tablas escrito manualmente ni deduce las filas de los datos de ejemplo.

## Alcance y origen

La instantánea versionada procede de la base local de demostración creada al ejecutar PulpeStock con las migraciones y la inicialización de acceso. Sus registros son ejemplos del producto, no observaciones del negocio real ni una lectura de la instancia de Render. Los recuentos se obtuvieron mediante `COUNT(*)` dentro de la misma transacción de lectura que el esquema.

Se exportan diez tablas: las tres del inventario y las siete de ASP.NET Core Identity. Se excluyen las tablas internas `sqlite_*` y los registros técnicos `__EFMigrationsHistory` y `__EFMigrationsLock`, que no forman parte del modelo de negocio y acceso.

En esta instantánea hay ocho relaciones de llave foránea y cinco tablas con filas. `Conteos` y `Productos` comparten el máximo de tres filas; para declarar una sola tabla se utiliza `Conteos`. Estos números describen exclusivamente el archivo versionado y deben volver a calcularse al regenerarlo.

## Formato

La raíz contiene `generado_at` en UTC, `motor` con valor `sqlite` y el arreglo `tablas`. Cada tabla incluye `nombre`, `filas`, `columnas`, `indices`, `relaciones` y `politicas_rls`. Cada columna informa su tipo físico, si pertenece a la llave primaria y si admite nulos. Las llaves compuestas conservan todas sus columnas y cada relación identifica la tabla y columnas de destino.

Los índices incluyen los declarados por EF Core y los índices automáticos de SQLite, cuando existen. El archivo exporta nombres y metadatos de columnas, incluidos los nombres de columnas de Identity, pero no sus valores. No contiene correos, contraseñas, hashes de contraseñas, tokens ni claves de protección.

## Políticas de acceso y límite de RLS

SQLite no implementa políticas nativas de seguridad por fila como PostgreSQL. Por eso `politicas_rls` queda vacío en todas las tablas. No se registran nombres de políticas ficticias para satisfacer el formato.

Las reglas que sí existen se aplican en ASP.NET Core antes de entregar o modificar los datos:

| Tablas | Regla de acceso | Evidencia |
| --- | --- | --- |
| `Productos` | Sesión autenticada con rol `Encargada` para el catálogo, mantenimiento y reportes | [`ProductosController`](../src/PulpeStock.Web/Controllers/ProductosController.cs), [`ReportesController`](../src/PulpeStock.Web/Controllers/ReportesController.cs) |
| `Conteos` y `PaquetesContados` | El mismo rol para registrar conteos, consultar el desglose y descargar historial | [`ProductosController`](../src/PulpeStock.Web/Controllers/ProductosController.cs), [`ReportesController`](../src/PulpeStock.Web/Controllers/ReportesController.cs) |
| Metadatos de todas las tablas exportadas | Sesión y rol `Encargada`, sin caché de la respuesta | [`PortalController`](../src/PulpeStock.Web/Controllers/PortalController.cs) |

Estas reglas no son RLS: una conexión directa al archivo no pasa por los controladores. La protección del archivo depende además de los permisos del sistema operativo. Si la evaluación exige políticas nativas en dos tablas, ese requisito queda pendiente con SQLite y necesitaría una decisión de persistencia distinta e implementación real, no un cambio de etiqueta en el JSON.

## Regenerar desde una base local

Desde la raíz del repositorio, indicá un archivo existente y el destino:

```bash
dotnet run --project tools/PulpeStock.DbExport -- "ruta/a/pulpestock.db" docs/db-export.json
```

La herramienta abre la base en modo de solo lectura, no aplica migraciones, no crea usuarios y rechaza una ruta de origen inexistente. Muestra los totales de tablas, relaciones, tablas pobladas y la tabla con más filas. La fecha corresponde a la ejecución efectiva; antes de entregar se debe comprobar que la instantánea esté dentro de los últimos 45 días.

## Regenerar desde la aplicación publicada

Una vez desplegada esta versión, iniciá sesión, abrí el panel y utilizá **Descargar esquema JSON**, o visitá `/admin/exportar-esquema`. La descarga refleja esa instalación en el momento de la solicitud. Para usarla como evidencia, reemplazá `docs/db-export.json`, revisá el diff y guardá la actualización mediante un PR con prefijo `docs:`.

No cambies manualmente los recuentos para hacerlos coincidir con el formulario. Si el formulario pide números, utilizá los de la instantánea que efectivamente esté publicada en el repositorio.

## Referencias

- [Consultas PRAGMA de SQLite](https://www.sqlite.org/pragma.html).
- [Permisos y funciones SQL no implementadas por SQLite](https://www.sqlite.org/omitted.html).
