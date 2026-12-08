param(
    [switch]$NoBuild,
    [switch]$NoRestore
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$resultados = Join-Path $repoRoot ('coverage/.resultados/' + [guid]::NewGuid().ToString('N'))
$argumentos = @('test', (Join-Path $repoRoot 'PulpeStock.sln'), '--configuration', 'Release',
    '--collect:XPlat Code Coverage', '--settings', (Join-Path $repoRoot 'coverage.runsettings'),
    '--results-directory', $resultados, '--disable-build-servers', '-m:1', '-p:UseSharedCompilation=false')
if ($NoBuild) { $argumentos += '--no-build' }
if ($NoRestore) { $argumentos += '--no-restore' }

& dotnet @argumentos
if ($LASTEXITCODE -ne 0) { throw 'Las pruebas o la recolección de cobertura fallaron.' }

$informes = @(Get-ChildItem -LiteralPath $resultados -Recurse -File -Filter 'coverage.info')
if ($informes.Count -ne 1) { throw 'Se esperaba un único informe LCOV del proyecto de pruebas.' }
$lineas = foreach ($linea in [System.IO.File]::ReadAllLines($informes[0].FullName)) {
    if ($linea.StartsWith('SF:')) {
        $relativa = [System.IO.Path]::GetRelativePath($repoRoot, $linea.Substring(3)).Replace('\', '/')
        if ($relativa.StartsWith('../')) { throw 'El informe referencia código fuera del repositorio.' }
        'SF:' + $relativa
    } else { $linea }
}
$destino = Join-Path $repoRoot 'coverage/lcov.info'
[System.IO.File]::WriteAllLines($destino, $lineas, [System.Text.UTF8Encoding]::new($false))

$totales = 0L
$cubiertas = 0L
foreach ($linea in $lineas) {
    if ($linea.StartsWith('LF:')) { $totales += [long]$linea.Substring(3) }
    if ($linea.StartsWith('LH:')) { $cubiertas += [long]$linea.Substring(3) }
}
if ($totales -eq 0) { throw 'El reporte no contiene líneas instrumentadas.' }
$porcentaje = 100.0 * $cubiertas / $totales
Write-Output ('Cobertura de líneas: {0}/{1} = {2:F2}%' -f $cubiertas, $totales, $porcentaje)
if ($porcentaje -lt 60) { throw 'La cobertura es inferior al mínimo de 60%.' }
