# Contribuir a PulpeStock

PulpeStock utiliza un flujo de ramas por objetivo, basado en GitHub Flow. Cada funcionalidad, corrección o refactor parte de `main` actualizado y se propone mediante un pull request hacia esa misma rama. No se utilizan ramas permanentes `develop`, `release` ni `hotfix`.

## Comenzar un cambio

Antes de crear una rama, revisá `git status` y guardá los cambios que tengas pendientes. Luego actualizá las referencias y creá la rama directamente desde la versión remota de `main`:

```bash
git fetch origin
git switch -c feat/nombre-del-cambio origin/main
```

Elegí el prefijo según el objetivo: `feat/` para funcionalidades, `fix/` para correcciones, `refactor/` para reorganizar código sin cambiar su comportamiento, `test/` para pruebas y `docs/` para documentación. Cada rama debe concentrarse en un objetivo y mantenerse abierta el menor tiempo práctico.

## Escribir commits

Cada commit debe representar un cambio coherente y describir su intención con esta estructura:

```text
tipo(alcance opcional): descripción en imperativo
```

Ejemplos aplicables al proyecto:

```text
feat(inventario): agrega el filtro por estado
fix(conteos): conserva el cero en la exportación
refactor: comparte la consulta del último conteo
test(reportes): cubre los filtros de fechas
docs: explica el flujo de contribución
ci: ejecuta las pruebas en configuración Release
```

Usá `feat`, `fix`, `refactor`, `test`, `docs` o `ci` según el contenido real. Evitá títulos genéricos como `cambios` o `actualización`. No mezcles una funcionalidad con una limpieza extensa que pueda revisarse por separado.

## Validar el cambio

Desde la raíz del repositorio, ejecutá las pruebas en la misma configuración que utiliza GitHub Actions:

```bash
dotnet restore PulpeStock.sln
dotnet test PulpeStock.sln --no-restore --configuration Release
```

Si cambia una pantalla o un formulario, comprobá también el recorrido afectado en la aplicación:

```bash
dotnet run --project src/PulpeStock.Web --urls http://localhost:5080
```

Para cambios de persistencia, revisá la migración y la conservación de productos, mínimos y conteos existentes. Para un refactor, compará el comportamiento antes y después utilizando las mismas pruebas. Si solo cambia documentación, verificá sus rutas, enlaces y comandos; indicá ese alcance en el PR.

## Abrir y revisar el pull request

Publicá la rama y abrí un PR con base `main`:

```bash
git push -u origin HEAD
```

El título del PR también debe utilizar el formato convencional. La plantilla solicita el problema resuelto, los cambios, la validación ejecutada y los pasos de comprobación manual que correspondan. Registrá resultados observados; no marques como realizada una comprobación pendiente.

Antes de integrar, revisá que el diff corresponda al objetivo, que no incluya archivos generados o datos locales y que no haya conflictos. Comprobá el resultado del workflow `Compilación y pruebas`, definido en `.github/workflows/ci.yml`. Ese workflow ejecuta las pruebas tanto en los PR como en los cambios que llegan a `main`.

## Integrar y cerrar la rama

Para conservar los commits individuales, utilizá `Create a merge commit`. Al confirmar, redactá también el título del commit de integración con un prefijo, por ejemplo `feat: integra el filtro por estado`. Si se utiliza `Squash and merge`, el resultado será un único commit: revisá que su título conserve el prefijo del PR.

Una vez integrado el cambio, sincronizá la rama principal local y comprobá el resultado del workflow en `main`. La rama de trabajo puede eliminarse cuando se haya confirmado su integración. El siguiente avance debe comenzar otra vez desde `origin/main` actualizado.
