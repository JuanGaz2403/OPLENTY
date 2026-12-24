param(
    [string]$BaseUrl = "http://localhost:5147",
    [string]$NodeCode = "SEN-01",
    [decimal]$SoilMoisturePct = 24,
    [decimal]$TemperatureC = 32,
    [switch]$Restore
)

if ($Restore) {
    $SoilMoisturePct = 68
    $TemperatureC = 24
}

$endpoint = "$($BaseUrl.TrimEnd('/'))/api/telemetry/ingest"
$payload = @{
    nodeCode        = $NodeCode
    soilMoisturePct = $SoilMoisturePct
    temperatureC    = $TemperatureC
} | ConvertTo-Json -Compress

Write-Host "Enviando telemetria IoT -> $endpoint" -ForegroundColor Cyan
Write-Host "Payload: $payload" -ForegroundColor DarkGray

try {
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($payload)
    $response = Invoke-RestMethod -Uri $endpoint -Method Post -ContentType "application/json; charset=utf-8" -Body $bytes -ErrorAction Stop

    Write-Host ""
    Write-Host "Lectura registrada (#$($response.readingId))" -ForegroundColor Green
    Write-Host "  Lote:           $($response.landLotName) (ID $($response.landLotId))"
    Write-Host "  Nodo:           $($response.nodeCode)"
    Write-Host "  Humedad / Temp: $($response.soilMoisturePct)% / $($response.temperatureC) C (Umbral: $($response.moistureThresholdPct)%)"
    Write-Host "  Estado:         $($response.previousStatus) -> $($response.newStatus) (Cambio: $($response.statusChanged))"

    if ($response.alertTriggered -and $response.alert) {
        Write-Host "  ALERTA NUEVA:   #$($response.alert.id) [$($response.alert.severity)] $($response.alert.title)" -ForegroundColor Red
        Write-Host "  Descripcion:    $($response.alert.description)" -ForegroundColor Yellow
    } elseif ($response.alert) {
        Write-Host "  Alerta abierta: #$($response.alert.id) [$($response.alert.severity)] $($response.alert.title) (actualizada)" -ForegroundColor Yellow
    } else {
        Write-Host "  Sin alerta activa." -ForegroundColor Green
    }

    Write-Host "  Mensaje:        $($response.message)" -ForegroundColor White
}
catch {
    Write-Host ""
    Write-Host "Error al enviar telemetria a $endpoint" -ForegroundColor Red
    Write-Host "Detalle: $($_.Exception.Message)" -ForegroundColor Yellow
    Write-Host "Asegurate de que OPlenty.Api este ejecutandose:" -ForegroundColor Cyan
    Write-Host "  dotnet run --project src/OPlenty.Api" -ForegroundColor White
    exit 1
}
