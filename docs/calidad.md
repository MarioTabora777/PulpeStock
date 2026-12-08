# Cobertura y análisis estático

## Medir la cobertura

Desde PowerShell, con el SDK de .NET 10 instalado:

```powershell
./scripts/medir-cobertura.ps1
```

El script ejecuta la suite en Release con Coverlet, genera `coverage/lcov.info` y falla si las pruebas no pasan o la cobertura de líneas queda por debajo del 60 %. Las rutas del informe son relativas al repositorio para que pueda consultarse fuera del equipo que lo generó.

La medición incluida en este cambio registró **101 pruebas aprobadas, 662 líneas cubiertas de 705 instrumentadas: 93,90 %**. El informe es una captura de esa ejecución; debe regenerarse al cambiar el código o las pruebas. Los resultados de una ejecución posterior pueden variar.

El alcance es el ensamblado `PulpeStock.Web`, incluidas sus reglas, controladores, seguridad, persistencia y las expresiones Razor instrumentadas. Se excluyen las migraciones y el snapshot generados por Entity Framework, los atributos de código generado y el propio ensamblado de pruebas. La herramienta de consola de exportación no forma parte de este porcentaje.

`coverage.runsettings` configura LCOV, OpenCover y Cobertura. Los informes originales quedan en `coverage/.resultados/` y no se versionan. GitHub Actions publica el LCOV y el OpenCover como artefactos del trabajo de pruebas. Coverlet Collector 10.1.1 se integra con el ejecutor VSTest del proyecto.

## Configurar SonarQube Cloud

El proyecto de Sonar debe ser público y estar en `sonarcloud.io`, el servicio consultado por el evaluador. El repositorio contiene el workflow de análisis, pero la cuenta, la organización y el proyecto se crean desde Sonar.

1. Iniciar sesión en [SonarQube Cloud](https://sonarcloud.io/login) con GitHub.
2. Importar la cuenta personal o la organización que contiene `PulpeStock`. Al instalar la aplicación de GitHub, conceder acceso a este repositorio. Seleccionar el plan gratuito e importar el repositorio como proyecto público.
3. En el proyecto, elegir **Administration → Analysis Method → With GitHub Actions**, y el procedimiento para **.NET**. Desactivar **Automatic Analysis** si estuviera habilitado: este proyecto utiliza el análisis durante la compilación.
4. Copiar los valores reales de **Project key** y **Organization key** que muestra Sonar. No tienen que coincidir con el nombre visible del proyecto o de la cuenta.
5. En GitHub, abrir **Settings → Secrets and variables → Actions → Variables** y crear las variables de repositorio `SONAR_PROJECT_KEY` y `SONAR_ORGANIZATION` con esos valores.
6. En Sonar, generar un token personal desde **My Account → Security**. Guardarlo directamente en **Settings → Secrets and variables → Actions → Secrets** de GitHub, como secreto de repositorio llamado `SONAR_TOKEN`. No incluirlo en archivos, capturas públicas ni mensajes.
7. Integrar la rama mediante un PR a `main`. El push ejecuta el análisis. Para repetirlo, abrir **Actions → Análisis SonarCloud → Run workflow** y seleccionar `main`.

El workflow utiliza SonarScanner para .NET 12.1.0: inicia el análisis, compila la solución, ejecuta las pruebas, importa OpenCover y publica los resultados. Espera la respuesta del Quality Gate y falla si este no se aprueba. El análisis se limita al alcance de los proyectos .NET y excluye las migraciones generadas.

Si faltan las dos variables, el trabajo se omite. Un trabajo omitido **no demuestra** que el código pasó Sonar. Si están configuradas pero falta el token, el trabajo falla con un mensaje que indica qué secreto hace falta.

## Advertencias revisadas

El paquete de desarrollo `SonarAnalyzer.CSharp` 10.36.0.15337 permite revisar advertencias durante la compilación local. Esta revisión no sustituye el análisis del servicio ni su Quality Gate.

En este cambio se corrigieron siete advertencias:

- **S6931**, en `AccesoController`, `InicioController` y `PortalController`: se declararon las rutas de cada controlador y sus acciones relativas. En el portal, por ejemplo, el prefijo `admin` queda en la clase y la exportación en `exportar-esquema`. Las URLs conservan su comportamiento.
- **S6966**, en `Program.cs`: se sustituyó `Run()` por `await RunAsync()` para utilizar el arranque asíncrono.
- **S1118**, en la clase parcial `Program`: se declaró un constructor protegido. La clase sigue disponible como punto de entrada de las pruebas de integración.
- **S8969**, en el login: se eliminó el operador de supresión de nulabilidad después de `Url.IsLocalUrl`, cuya anotación ya garantiza un valor no nulo cuando devuelve verdadero.
- **S927**, en `InventarioDbContext`: el parámetro de `OnModelCreating` se llamó `builder`, igual que en el método de la clase base de Identity.

Después de estos cambios, las 101 pruebas siguen aprobadas. La compilación local conserva dos advertencias S1144 sobre setters privados de identificadores usados por Entity Framework y una S2077 sobre el conteo de tablas. Esta última requiere revisar que los nombres provienen de `sqlite_schema` y que `Citar` escapa las comillas de los identificadores; los nombres de tablas no se pueden pasar como parámetros SQL. No se han desactivado estas reglas globalmente. La revisión local no determina cómo clasificará el servicio esos hallazgos.

## Datos para el entregable

La cobertura del LCOV incluido es **93,90 %**. El SHA que se entregue como corrección debe corresponder al commit que cambia los controladores y `Program.cs`, no solamente al que instala el analizador.

La clave pública del proyecto, el número de code smells, los bugs, las vulnerabilidades, la duplicación, las líneas analizadas y el estado del Quality Gate se toman del análisis publicado en Sonar. No están disponibles hasta configurar el servicio y completar su primera ejecución. El umbral del curso debe comprobarse además del Quality Gate, porque sus condiciones pueden ser distintas.

Referencias: [alta con GitHub](https://docs.sonarsource.com/sonarqube-cloud/getting-started/github), [análisis con GitHub Actions](https://docs.sonarsource.com/sonarqube-cloud/analyzing-source-code/ci-based-analysis/github-actions-for-sonarcloud), [cobertura en .NET](https://docs.sonarsource.com/sonarqube-cloud/analyzing-source-code/test-coverage/dotnet-test-coverage).
