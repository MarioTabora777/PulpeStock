# Publicar PulpeStock para una demostración

El despliegue utiliza el mismo proyecto ASP.NET Core MVC del inventario. La portada y el login son públicos; el panel, el catálogo, los conteos y las descargas requieren una sesión con el rol `Encargada`. ASP.NET Core Identity guarda el hash de la contraseña en SQLite. No existe registro público de usuarios.

## Preparar la rama

Integrá el PR de publicación en `main` después de revisar las pruebas y la construcción del contenedor en GitHub Actions. Conservá el prefijo convencional en el título del commit de integración.

El repositorio contiene un `Dockerfile` de varias etapas y un Blueprint `render.yaml`. El contenedor ejecuta .NET 10 como usuario sin privilegios y escucha en el puerto 10000. La ruta de comprobación es `/api/health`; responde JSON y verifica la conexión a la base de datos.

## Crear el servicio en Render

1. Creá una cuenta en [Render](https://dashboard.render.com/register) y vinculá tu cuenta de GitHub.
2. Elegí **New > Blueprint** y seleccioná el repositorio `MarioTabora777/PulpeStock`, con la rama `main`. El archivo `render.yaml` define un único servicio Docker en el plan **Free**.
3. Ingresá `Acceso__CorreoInicial` y `Acceso__ClaveInicial` en los campos secretos del formulario. Elegí una contraseña propia de al menos doce caracteres con mayúsculas, minúsculas, números y un símbolo. No la escribás en el repositorio, el README, un comentario de PR ni el chat.
4. Revisá que el plan seleccionado siga siendo **Free**, sin disco de pago ni otros servicios, y comenzá el despliegue.
5. Esperá a que el servicio indique **Live**. Abrí el subdominio HTTPS que asigne Render y comprobá el acceso antes de llenar la plataforma del curso.

El Blueprint deja los secretos con `sync: false`, por lo que se ingresan durante la creación. Las actualizaciones posteriores de esos valores se gestionan en **Environment** del servicio. La cuenta inicial se crea solo si su correo todavía no existe; cambiar la variable de contraseña no restablece una cuenta que ya esté en una base persistente.

Render proporciona `RENDER_EXTERNAL_URL`; la aplicación la utiliza para los metadatos canónicos y Open Graph. Si se utiliza un dominio personalizado, configurá `Publicacion__Url` con su origen HTTPS definitivo, sin una ruta adicional.

El valor `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` del Blueprint permite interpretar el HTTPS que termina en el proxy de Render. Ese ajuste se utiliza aquí detrás del proxy del proveedor; para otro alojamiento se debe revisar qué proxies son confiables antes de reutilizarlo. No se necesita un servidor Node, una exportación estática ni un proceso adicional para la interfaz.

## URLs para el entregable

Reemplazá `TU-SERVICIO.onrender.com` por el dominio que aparezca en el panel de Render. Estas direcciones son un formato de referencia, no una publicación ya realizada.

| Campo | URL |
| --- | --- |
| Sitio público | `https://TU-SERVICIO.onrender.com/` |
| Inicio de sesión | `https://TU-SERVICIO.onrender.com/login` |
| Portal privado | `https://TU-SERVICIO.onrender.com/admin` |
| Healthcheck JSON | `https://TU-SERVICIO.onrender.com/api/health` |

El código `LEARN-CAP-33FEE1B7` permanece en el README, en una etiqueta meta del sitio y en `/verificacion.txt`.

## Comprobar el comportamiento publicado

- Abrí `/` en una ventana privada: debe mostrarse la portada, sin productos ni conteos del inventario.
- Solicitá `/admin`, `/Productos` y `/Reportes?descargar=true` sin sesión: deben redirigir al login sin entregar datos privados.
- Entrá con la cuenta configurada, registrá un conteo y comprobá su historial. Cerrá la sesión y verificá que ya no podés volver al área privada.
- Abrí `/api/health`: debe responder HTTP 200, `application/json` y `status: "ok"` cuando la base esté disponible.
- Solicitá una dirección inexistente: debe conservar HTTP 404 y mostrar una página que permita continuar.
- Revisá la portada en un teléfono y la pestaña **Application** de las herramientas del navegador: manifest, iconos y service worker deben estar disponibles.
- Comprobá `/robots.txt` y `/verificacion.txt`. Los encabezados de las respuestas deben incluir CSP, protección contra MIME sniffing, restricción de marcos y HSTS en producción.

El login limita solicitudes por dirección de conexión y bloquea la cuenta durante quince minutos después de cinco intentos fallidos. Tanto el login como las operaciones de inventario utilizan tokens antifalsificación. Las cookies de producción son `Secure`, `HttpOnly` y `SameSite=Lax`; el área privada responde con `Cache-Control: no-store`.

## Alcance de la PWA

El manifest tiene nombre, identificador, inicio, alcance, colores e iconos PNG de 192 y 512 píxeles, además de un icono maskable. El service worker conserva únicamente una lista explícita de archivos públicos y una pantalla de falta de conexión. Las navegaciones consultan la red; los formularios POST, el login y el inventario no se guardan en su caché.

Esto permite instalar la aplicación y mostrar una respuesta segura cuando no hay red. No implementa creación de conteos sin conexión ni sincronización diferida. Ese comportamiento requiere una decisión y pruebas adicionales para el entregable de funcionamiento offline. Si cambian los recursos públicos precargados, se debe incrementar la versión de su caché en `service-worker.js`.

## Límites de la instancia gratuita

Render Free puede suspender el servicio por inactividad y perder los cambios del sistema de archivos al reiniciar. Una SQLite local en ese plan no conserva sus datos de forma duradera. Por eso el Blueprint habilita `Demostracion__Habilitada=true`: muestra un aviso y genera productos de ejemplo cuando la base está vacía.

No se deben cargar datos reales del negocio en esta instancia de demostración. Para una operación duradera se necesita almacenamiento persistente, una estrategia de respaldo y una revisión del ADR de persistencia. La incorporación de un disco o un plan de pago requiere una decisión explícita del responsable.

Las claves de protección de cookies se guardan en el directorio configurado por `Acceso__DirectorioClaves`. En el contenedor se utiliza `/app/data/keys`; su almacenamiento tiene la misma limitación que la base. En una instalación persistente, ese directorio debe conservarse y restringirse al usuario del proceso.

## Probar un contenedor local

```powershell
docker build -t pulpestock:local .
$env:Acceso__CorreoInicial = Read-Host 'Correo inicial'
$env:Acceso__ClaveInicial = [System.Net.NetworkCredential]::new('', (Read-Host 'Contraseña inicial' -AsSecureString)).Password
docker run --rm -p 5080:10000 -e ASPNETCORE_ENVIRONMENT=Development -e Acceso__CorreoInicial -e Acceso__ClaveInicial -e Demostracion__Habilitada=true pulpestock:local
```

La dirección local es `http://localhost:5080`. `Development` permite esa prueba HTTP; el servicio publicado debe conservar `Production` y HTTPS. El comando anterior es una demo temporal sin volumen persistente.

## Referencias

- [Render Free y sus límites](https://render.com/docs/free).
- [Docker en Render](https://render.com/docs/docker).
- [Especificación de Blueprints y variables secretas](https://render.com/docs/blueprint-spec).
- [ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-10.0).
