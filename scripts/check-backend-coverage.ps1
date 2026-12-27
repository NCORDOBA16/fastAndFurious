param(
    [string]$ResultsDirectory = "coverage/backend"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$backend = Join-Path $root "backend"
$resultsPath = if ([System.IO.Path]::IsPathRooted($ResultsDirectory)) {
    $ResultsDirectory
} else {
    Join-Path $root $ResultsDirectory
}

if (Test-Path $resultsPath) {
    Remove-Item -Recurse -Force $resultsPath
}

Push-Location $backend
try {
    dotnet test FastAndFurious.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage" --results-directory $resultsPath --logger "console;verbosity=minimal"
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}
finally {
    Pop-Location
}

$report = Get-ChildItem -Path $resultsPath -Recurse -Filter "coverage.cobertura.xml" | Select-Object -First 1
if (-not $report) {
    Write-Error "No se encontró coverage.cobertura.xml"
}

[xml]$xml = Get-Content -LiteralPath $report.FullName
$lineRate = [double]$xml.coverage.'line-rate'
$branchRate = [double]$xml.coverage.'branch-rate'
$linePct = [math]::Round($lineRate * 100, 2)
$branchPct = [math]::Round($branchRate * 100, 2)

Write-Host "Cobertura backend: líneas $linePct% | ramas $branchPct%"
Write-Host "Reporte: $($report.FullName)"

if ($lineRate -lt 0.90 -or $branchRate -lt 0.90) {
    Write-Error "La cobertura backend está por debajo del 90% en líneas o ramas."
}
