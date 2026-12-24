using Microsoft.EntityFrameworkCore;
using OPlenty.Api.Data;
using OPlenty.Api.Data.Entities;
using OPlenty.Api.Infrastructure;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;
using OPlenty.Shared.Rules;

namespace OPlenty.Api.Services;

public interface ITelemetryService
{
    /// <summary>Guarda la lectura, recalcula HealthStatus y crea/actualiza alertas. Devuelve null si el nodo/lote no existe.</summary>
    Task<(TelemetryIngestResultDto? Result, string? Error)> IngestAsync(TelemetryIngestDto dto, CancellationToken ct = default);

    /// <summary>Recalcula el estado del lote con su última lectura (p. ej. tras cambiar el umbral).</summary>
    Task RecalculateLotStatusAsync(int landLotId, CancellationToken ct = default);
}

public class TelemetryService(OPlentyDbContext db, ILogger<TelemetryService> logger) : ITelemetryService
{
    public async Task<(TelemetryIngestResultDto? Result, string? Error)> IngestAsync(TelemetryIngestDto dto, CancellationToken ct = default)
    {
        var node = await ResolveNodeAsync(dto, ct);
        if (node is null)
            return (null, "No se encontró el nodo IoT. Envía IoTNodeId, NodeCode (p. ej. SEN-01) o un LandLotId con sensor de suelo.");

        var lot = await db.LandLots
            .Include(l => l.AlertSettings)
            .Include(l => l.Crops)
            .FirstAsync(l => l.Id == node.LandLotId, ct);

        var now = DateTime.UtcNow;
        var reading = new SensorReading
        {
            IoTNodeId = node.Id,
            LandLotId = lot.Id,
            SoilMoisturePct = dto.SoilMoisturePct,
            TemperatureC = dto.TemperatureC,
            RecordedAt = dto.RecordedAt?.ToUniversalTime() ?? now
        };
        db.SensorReadings.Add(reading);
        node.LastSeenAt = now;
        if (node.Status == NodeStatus.Inactivo) node.Status = NodeStatus.Activo;

        var threshold = lot.AlertSettings?.MoistureThresholdPct ?? lot.MoistureThresholdPct;
        var previous = lot.HealthStatus;
        var next = HealthRules.Evaluate(dto.SoilMoisturePct, dto.TemperatureC, threshold);
        lot.HealthStatus = next;

        var crop = lot.Crops.OrderByDescending(c => c.PlantingDate).FirstOrDefault();
        if (crop is not null && previous != next)
            crop.RecommendedAction = HealthRules.RecommendedActionFor(next);

        FieldAlert? alert = null;
        var triggered = false;

        if (dto.SoilMoisturePct < threshold)
        {
            var severity = HealthRules.ToAlertSeverity(next, lot.AlertSettings?.SeverityLevel ?? AlertSeverity.Alta);
            var (title, description) = BuildAlertText(next, dto, threshold, crop?.Name);

            alert = await db.FieldAlerts
                .Where(a => a.LandLotId == lot.Id && (a.Status == AlertStatus.Pendiente || a.Status == AlertStatus.EnRevision))
                .OrderByDescending(a => a.CreatedAt)
                .FirstOrDefaultAsync(ct);

            if (alert is null)
            {
                alert = new FieldAlert
                {
                    LandLotId = lot.Id,
                    Title = title,
                    Description = description,
                    Severity = severity,
                    Status = AlertStatus.Pendiente,
                    SoilMoisturePct = dto.SoilMoisturePct,
                    TemperatureC = dto.TemperatureC,
                    CreatedAt = now
                };
                db.FieldAlerts.Add(alert);
                triggered = true;
            }
            else
            {
                // Ya existe una alerta abierta: se actualiza con la última evidencia y se escala si empeora.
                alert.SoilMoisturePct = dto.SoilMoisturePct;
                alert.TemperatureC = dto.TemperatureC;
                alert.Description = description;
                if (severity > alert.Severity)
                {
                    alert.Severity = severity;
                    alert.Title = title;
                }
            }
        }

        await db.SaveChangesAsync(ct);

        if (alert is not null) alert.LandLot = lot;
        logger.LogInformation("Telemetría {Node}: {Moisture}% / {Temp}°C → {Lot} {Prev}→{Next} (alerta nueva: {Triggered})",
            node.Code, dto.SoilMoisturePct, dto.TemperatureC, lot.Name, previous, next, triggered);

        var result = new TelemetryIngestResultDto
        {
            ReadingId = reading.Id,
            LandLotId = lot.Id,
            LandLotName = lot.Name,
            NodeCode = node.Code,
            SoilMoisturePct = dto.SoilMoisturePct,
            TemperatureC = dto.TemperatureC,
            MoistureThresholdPct = threshold,
            PreviousStatus = previous,
            NewStatus = next,
            StatusChanged = previous != next,
            AlertTriggered = triggered,
            Alert = alert?.ToDto(),
            Message = triggered
                ? $"⚠ {lot.Name}: humedad {dto.SoilMoisturePct:0.#} % por debajo del umbral ({threshold:0.#} %). Alerta {alert!.Severity.ToDisplay()} creada."
                : alert is not null
                    ? $"{lot.Name}: humedad bajo umbral; se actualizó la alerta abierta #{alert.Id}."
                    : $"{lot.Name}: lectura registrada. Estado {next.ToDisplay()}."
        };
        return (result, null);
    }

    public async Task RecalculateLotStatusAsync(int landLotId, CancellationToken ct = default)
    {
        var lot = await db.LandLots.Include(l => l.AlertSettings).FirstOrDefaultAsync(l => l.Id == landLotId, ct);
        if (lot is null) return;
        var latest = await db.SensorReadings.Where(r => r.LandLotId == landLotId)
            .OrderByDescending(r => r.RecordedAt).FirstOrDefaultAsync(ct);
        if (latest is null) return;
        var threshold = lot.AlertSettings?.MoistureThresholdPct ?? lot.MoistureThresholdPct;
        lot.HealthStatus = HealthRules.Evaluate(latest.SoilMoisturePct, latest.TemperatureC, threshold);
        await db.SaveChangesAsync(ct);
    }

    private async Task<IoTNode?> ResolveNodeAsync(TelemetryIngestDto dto, CancellationToken ct)
    {
        if (dto.IoTNodeId is { } id)
            return await db.IoTNodes.FirstOrDefaultAsync(n => n.Id == id, ct);

        if (!string.IsNullOrWhiteSpace(dto.NodeCode))
        {
            var code = dto.NodeCode.Trim().ToUpperInvariant();
            return await db.IoTNodes.FirstOrDefaultAsync(n => n.Code == code, ct);
        }

        if (dto.LandLotId is { } lotId)
            return await db.IoTNodes
                .Where(n => n.LandLotId == lotId)
                .OrderBy(n => n.Type == NodeType.SensorSuelo ? 0 : 1)
                .ThenBy(n => n.Id)
                .FirstOrDefaultAsync(ct);

        return null;
    }

    private static (string Title, string Description) BuildAlertText(LotHealthStatus status, TelemetryIngestDto dto, decimal threshold, string? crop)
    {
        var cropText = crop is null ? string.Empty : $" en {crop.ToLowerInvariant()}";
        var evidence = $"{dto.SoilMoisturePct:0.#} % de humedad · {dto.TemperatureC:0.#} °C";
        return status == LotHealthStatus.Critico
            ? ("Estrés hídrico", $"Estrés hídrico — {evidence}. Humedad por debajo del umbral ({threshold:0.#} %){cropText}. Revisar riego y hojas de inmediato.")
            : ("Humedad baja", $"Humedad baja — {evidence}. Por debajo del umbral configurado ({threshold:0.#} %){cropText}. Programar riego hoy.");
    }
}
