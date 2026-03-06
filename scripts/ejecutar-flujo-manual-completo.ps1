param(
    [string]$BaseUrl = 'http://localhost:5224/api/reclamos',
    [string]$ExcelPath1 = '',
    [string]$ExcelPath2 = '',
    [int]$ReclamoId = 12,
    [switch]$CrearNuevoReclamo,
    [string]$NumeroSuministro = 'SUM001',
    [string]$ClienteNombre = 'Cliente Demo',
    [int]$TipoReclamo = 1,
    [string]$PeriodoReclamado = '2026-01-01T00:00:00',
    [decimal]$ConsumoPeriodoReclamado = 180,
    [string]$Motivo = 'Ejecucion manual completa',
    [string]$Resolutor = 'Analista Manual'
)

$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($ExcelPath1)) {
    $ExcelPath1 = Join-Path $projectRoot 'Samples\HistoricoConsumo_Ejemplo.xlsx'
}

if ([string]::IsNullOrWhiteSpace($ExcelPath2)) {
    $ExcelPath2 = Join-Path $projectRoot 'Samples\HistoricoConsumo_Ejemplo.xlsx'
}

if (-not (Test-Path $ExcelPath1)) {
    throw "No se encontró ExcelPath1: $ExcelPath1"
}

if (-not (Test-Path $ExcelPath2)) {
    throw "No se encontró ExcelPath2: $ExcelPath2"
}

Write-Host '=== 0) METRICAS INICIALES ==='
$metricasAntes = Invoke-RestMethod -Uri "$BaseUrl/metricas" -Method Get
Write-Host "Total reclamos ANTES: $($metricasAntes.totalReclamos)"

Write-Host '=== 1) CARGAR 2 EXCEL ==='
$uploadRaw = & curl.exe -s -F "Archivos=@$ExcelPath1" -F "Archivos=@$ExcelPath2" "$BaseUrl/cargar-excel"
if (-not $uploadRaw) {
    throw 'No hubo respuesta al cargar Excel.'
}

$upload = $uploadRaw | ConvertFrom-Json
$upload | ConvertTo-Json -Depth 10

if ($CrearNuevoReclamo) {
    Write-Host '=== 2) REGISTRAR RECLAMO (NUEVO) ==='
    $payload = @{
        numeroSuministro = $NumeroSuministro
        clienteNombre = $ClienteNombre
        tipoReclamo = $TipoReclamo
        periodoReclamado = $PeriodoReclamado
        consumoPeriodoReclamado = $ConsumoPeriodoReclamado
        motivo = $Motivo
        resolutor = $Resolutor
    } | ConvertTo-Json

    $registro = Invoke-RestMethod -Uri "$BaseUrl/registrar" -Method Post -ContentType 'application/json' -Body $payload
    $ReclamoId = [int]$registro.id
    Write-Host "Reclamo creado: $ReclamoId"
}
else {
    Write-Host "=== 2) REUSAR RECLAMO EXISTENTE (SIN INCREMENTAR): $ReclamoId ==="
}

Write-Host '=== 3) EVALUAR AUTOMATICO ==='
$evaluacion = Invoke-RestMethod -Uri "$BaseUrl/$ReclamoId/evaluar" -Method Post
$evaluacion | ConvertTo-Json -Depth 10

Write-Host '=== 4) CONSULTAR RESULTADO ==='
$resultado = Invoke-RestMethod -Uri "$BaseUrl/$ReclamoId/resultado?incluirPdf=true" -Method Get
$resultado | ConvertTo-Json -Depth 10

Write-Host '=== 5) DESCARGAR EXCEL RESULTADO ==='
$outputDir = Join-Path $projectRoot 'Samples'
if (-not (Test-Path $outputDir)) {
    New-Item -ItemType Directory -Path $outputDir | Out-Null
}

$outputExcel = Join-Path $outputDir "resultado-reclamo-$ReclamoId-$(Get-Date -Format 'yyyyMMddHHmmss').xlsx"
Invoke-WebRequest -Uri "$BaseUrl/$ReclamoId/resultado-excel" -OutFile $outputExcel -UseBasicParsing
Write-Host "Excel descargado: $outputExcel"

Write-Host '=== 6) METRICAS FINALES ==='
$metricasDespues = Invoke-RestMethod -Uri "$BaseUrl/metricas" -Method Get
Write-Host "Total reclamos DESPUES: $($metricasDespues.totalReclamos)"

Write-Host '=== RESUMEN ==='
[PSCustomObject]@{
    ReclamoId = $ReclamoId
    TotalAntes = $metricasAntes.totalReclamos
    TotalDespues = $metricasDespues.totalReclamos
    RegistrosInsertados = $upload.registrosInsertados
    RegistrosOmitidos = $upload.registrosOmitidos
    Resultado = $evaluacion.resultado
    MontoRefacturado = $resultado.montoRefacturado
    ExcelResultado = $outputExcel
} | Format-List
