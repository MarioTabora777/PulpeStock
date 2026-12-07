## Problema y resultado

Explicá qué situación resuelve el cambio y cuál es el comportamiento esperado después de integrarlo.

## Cambios

Describí las modificaciones que ayuden a revisar el diff. Indicá las migraciones o los cambios de configuración cuando existan.

## Validación

Anotá los comandos ejecutados y sus resultados. Para cambios de código, la comprobación habitual es:

```bash
dotnet test PulpeStock.sln --configuration Release
```

Si alguna comprobación no corresponde al alcance, explicá por qué.

## Comprobación manual

Indicá los pasos para reproducir el recorrido afectado y el resultado esperado, o aclará por qué no se requiere una comprobación manual.

## Revisión antes de integrar

- [ ] La base del PR es `main` y el diff corresponde al objetivo.
- [ ] El título usa un prefijo como `feat:`, `fix:`, `refactor:`, `test:` o `docs:`.
- [ ] Se documentaron los resultados de validación.
- [ ] Se comprobó el resultado de GitHub Actions.
- [ ] Se revisó el título del commit que quedará en `main` al integrar.
