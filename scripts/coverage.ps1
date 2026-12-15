<#
.SYNOPSIS
    Corre los tests con cobertura (coverlet, "XPlat Code Coverage") y muestra el % de líneas cubiertas
    por carpeta del servidor (Services/, Tools/, ...). Sin servicios externos: todo local.
.EXAMPLE
    ./scripts/coverage.ps1                   # desde la raíz del repo (PowerShell 5.1 o 7)
    ./scripts/coverage.ps1 -MinServices 80   # falla (exit 1) si Services/ queda por debajo del 80 %
    ./scripts/coverage.ps1 -ResultsDir TestResults -SkipTests -MinServices 80   # CI: solo lee el reporte ya generado
#>
param(
    [string] $ResultsDir = 'TestResults/coverage',
    [double] $MinServices = 0,
    [switch] $SkipTests
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$results = Join-Path $root $ResultsDir

if (-not $SkipTests) {
    if (Test-Path $results) { Remove-Item $results -Recurse -Force }
    dotnet test (Join-Path $root 'UshuaiaOutdoorMcp.slnx') --collect:"XPlat Code Coverage" --results-directory $results
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

$report = Get-ChildItem $results -Recurse -Filter 'coverage.cobertura.xml' | Select-Object -First 1
if (-not $report) { Write-Error "No hay coverage.cobertura.xml en $results. Corré los tests con --collect:`"XPlat Code Coverage`"." }
$xml = New-Object System.Xml.XmlDocument
$xml.Load($report.FullName)

# Una línea puede aparecer en varias "clases" (lambdas, state machines de async): cuenta como cubierta si alguna la ejecutó.
# coverlet escribe filename relativo a <source> (o absoluto si hay varias raíces): se arma la ruta completa.
$source = ($xml.SelectNodes('//sources/source') | Select-Object -First 1).InnerText
$lines = @{}
foreach ($class in $xml.SelectNodes('//class')) {
    $file = $class.GetAttribute('filename')
    if (-not [System.IO.Path]::IsPathRooted($file) -and $source) { $file = Join-Path $source $file }
    $file = $file -replace '\\', '/'
    if ($file -notmatch 'src/UshuaiaOutdoorMcp/(.+)$') { continue }
    $relative = $Matches[1]
    $folder = if ($relative.Contains('/')) { $relative.Split('/')[0] + '/' } else { '(raíz)' }
    foreach ($line in $class.SelectNodes('lines/line')) {
        $key = "$relative`:$($line.GetAttribute('number'))"
        $hit = [int]$line.GetAttribute('hits') -gt 0
        if (-not $lines.ContainsKey($key)) { $lines[$key] = [pscustomobject]@{ Folder = $folder; Hit = $hit } }
        elseif ($hit) { $lines[$key].Hit = $true }
    }
}

$summary = $lines.Values | Group-Object Folder | Sort-Object Name | ForEach-Object {
    $covered = @($_.Group | Where-Object Hit).Count
    [pscustomobject]@{
        Carpeta    = $_.Name
        Lineas     = $_.Count
        Cubiertas  = $covered
        Porcentaje = [math]::Round(100.0 * $covered / $_.Count, 1)
    }
}
$summary | Format-Table -AutoSize
Write-Host "Reporte Cobertura: $($report.FullName)"

$services = $summary | Where-Object Carpeta -eq 'Services/'
if ($MinServices -gt 0 -and (-not $services -or $services.Porcentaje -lt $MinServices)) {
    Write-Host "Cobertura de Services/ = $($services.Porcentaje) % (mínimo $MinServices %)." -ForegroundColor Red
    exit 1
}
if ($services) { Write-Host "Cobertura de Services/: $($services.Porcentaje) %" }
