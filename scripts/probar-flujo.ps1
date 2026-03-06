param(
    [switch]$KeepServerRunning
)

$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$baseUrl = 'http://localhost:5224'
$swaggerUrl = "$baseUrl/swagger"
$excelPath = Join-Path $projectRoot 'Samples\HistoricoConsumo_Ejemplo.xlsx'
$serverLogOut = Join-Path $projectRoot 'scripts\api-run.out.log'
$serverLogErr = Join-Path $projectRoot 'scripts\api-run.err.log'

function Test-ApiReady {
    try {
        $resp = Invoke-WebRequest -Uri $swaggerUrl -UseBasicParsing -TimeoutSec 3
        return $resp.StatusCode -eq 200
    }
    catch {
        return $false
    }
}

function Wait-Api {
    param([int]$MaxRetries = 30)

    for ($i = 1; $i -le $MaxRetries; $i++) {
        if (Test-ApiReady) {
            return $true
        }
        Start-Sleep -Seconds 1
    }

    return $false
}

if (-not (Test-Path $excelPath)) {
    throw "No se encontró el archivo Excel de prueba en: $excelPath"
}

$startedByScript = $false
$serverProcess = $null

try {
    if (-not (Test-ApiReady)) {
        Write-Host 'Iniciando API en segundo plano...'
        if (Test-Path $serverLogOut) {
            Remove-Item $serverLogOut -Force
        }
        if (Test-Path $serverLogErr) {
            Remove-Item $serverLogErr -Force
        }

        $serverProcess = Start-Process -FilePath 'dotnet' `
            -ArgumentList "run --launch-profile http --project `"$projectRoot`"" `
            -WorkingDirectory $projectRoot `
            -RedirectStandardOutput $serverLogOut `
            -RedirectStandardError $serverLogErr `
            -PassThru

        $startedByScript = $true

        if (-not (Wait-Api)) {
            throw "La API no inició a tiempo. Revisa logs: $serverLogOut y $serverLogErr"
        }
    }

    Write-Host 'API activa. Ejecutando flujo completo...'

    $uploadRaw = & curl.exe -s -F "archivo=@$excelPath" "$baseUrl/api/reclamos/cargar-excel"
    if (-not $uploadRaw) {
        throw 'No se obtuvo respuesta en la carga de Excel.'
    }
    $upload = $uploadRaw | ConvertFrom-Json

    $json = '{"numeroSuministro":"SUM001","clienteNombre":"Cliente Demo","tipoReclamo":1,"periodoReclamado":"2026-01-01T00:00:00","consumoPeriodoReclamado":180,"motivo":"Validacion E2E","resolutor":"Analista Automatizado"}'
    $registro = Invoke-RestMethod -Uri "$baseUrl/api/reclamos/registrar" -Method Post -ContentType 'application/json' -Body $json
    $reclamoId = $registro.id

    $evaluacion = Invoke-RestMethod -Uri "$baseUrl/api/reclamos/$reclamoId/evaluar" -Method Post
    $resultado = Invoke-RestMethod -Uri "$baseUrl/api/reclamos/$reclamoId/resultado?incluirPdf=true" -Method Get
    $metricas = Invoke-RestMethod -Uri "$baseUrl/api/reclamos/metricas" -Method Get

    $resumen = [PSCustomObject]@{
        ReclamoId           = $reclamoId
        RegistrosInsertados = $upload.registrosInsertados
        RegistrosOmitidos   = $upload.registrosOmitidos
        Resultado           = $evaluacion.resultado
        VariacionPorcentual = [decimal]$evaluacion.variacionPorcentual
        MontoRefacturado    = [decimal]$resultado.montoRefacturado
        TienePdf            = [bool]($resultado.pdfBase64 -and $resultado.pdfBase64.Length -gt 0)
        TotalReclamos       = $metricas.totalReclamos
    }

    Write-Host 'Flujo completado con éxito:'
    $resumen | Format-List
}
finally {
    if ($startedByScript -and -not $KeepServerRunning -and $serverProcess) {
        try {
            if (-not $serverProcess.HasExited) {
                Stop-Process -Id $serverProcess.Id -Force
                Write-Host 'API detenida por el script.'
            }
        }
        catch {
        }
    }
}
