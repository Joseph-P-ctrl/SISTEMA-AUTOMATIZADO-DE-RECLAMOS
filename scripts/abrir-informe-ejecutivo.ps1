$projectRoot = Split-Path -Parent $PSScriptRoot
$reportPath = Join-Path $projectRoot 'docs\INFORME_EJECUTIVO_GESTION_RECLAMOS.html'

if (-not (Test-Path $reportPath)) {
    throw "No se encontró el informe: $reportPath"
}

Start-Process $reportPath
Write-Host "Informe ejecutivo abierto en navegador."
Write-Host "Para exportar a PDF, usa el botón 'Exportar a PDF' o Ctrl+P en el navegador."
