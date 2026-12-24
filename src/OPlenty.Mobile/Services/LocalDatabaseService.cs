using System.Text.Json;
using OPlenty.Mobile.Models;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;
using SQLite;

namespace OPlenty.Mobile.Services;

public interface ILocalDatabaseService
{
    Task SaveLotsCacheAsync(IEnumerable<LotSummaryDto> lots);
    Task<List<LotSummaryDto>> GetCachedLotsAsync();
    Task SaveAlertsCacheAsync(IEnumerable<FieldAlertDto> alerts);
    Task<List<FieldAlertDto>> GetCachedAlertsAsync();
    Task SavePendingInspectionAsync(PendingInspection inspection);
    Task<List<PendingInspection>> GetPendingInspectionsAsync();
    Task<int> GetPendingCountAsync();
    Task<(int Synced, int Failed, string Message)> SyncPendingAsync(IApiClientService api, CancellationToken ct = default);
}

public class LocalDatabaseService : ILocalDatabaseService
{
    private SQLiteAsyncConnection? _db;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private static bool _sqliteInitialized;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private async Task<SQLiteAsyncConnection> GetDbAsync()
    {
        if (_db is not null) return _db;

        await _initLock.WaitAsync();
        try
        {
            if (_db is not null) return _db;

            if (!_sqliteInitialized)
            {
                SQLitePCL.Batteries_V2.Init();
                _sqliteInitialized = true;
            }

            var path = Path.Combine(FileSystem.AppDataDirectory, "oplenty_offline.db3");
            _db = new SQLiteAsyncConnection(path);
            await _db.CreateTableAsync<CachedLandLot>();
            await _db.CreateTableAsync<CachedFieldAlert>();
            await _db.CreateTableAsync<PendingInspection>();
            return _db;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task SaveLotsCacheAsync(IEnumerable<LotSummaryDto> lots)
    {
        var db = await GetDbAsync();
        await db.DeleteAllAsync<CachedLandLot>();
        var rows = lots.Select(l => new CachedLandLot
        {
            Id = l.Id,
            Name = l.Name,
            CropName = l.CropName,
            AreaHectares = (double)l.AreaHectares,
            SoilMoisturePct = l.SoilMoisturePct.HasValue ? (double)l.SoilMoisturePct.Value : null,
            TemperatureC = l.TemperatureC.HasValue ? (double)l.TemperatureC.Value : null,
            HealthStatus = l.HealthStatus.ToString(),
            MoistureThresholdPct = (double)l.MoistureThresholdPct,
            CameraCode = l.CameraCode,
            SensorCode = l.SensorCode,
            RecommendedAction = l.RecommendedAction,
            BoundaryGeoJson = l.BoundaryGeoJson,
            UpdatedAtUtc = DateTime.UtcNow
        });
        await db.InsertAllAsync(rows);
    }

    public async Task<List<LotSummaryDto>> GetCachedLotsAsync()
    {
        var db = await GetDbAsync();
        var rows = await db.Table<CachedLandLot>().OrderBy(x => x.Name).ToListAsync();
        return rows.Select(r => new LotSummaryDto
        {
            Id = r.Id,
            Name = r.Name,
            CropName = r.CropName,
            AreaHectares = (decimal)r.AreaHectares,
            SoilMoisturePct = r.SoilMoisturePct.HasValue ? (decimal)r.SoilMoisturePct.Value : null,
            TemperatureC = r.TemperatureC.HasValue ? (decimal)r.TemperatureC.Value : null,
            HealthStatus = Enum.TryParse<LotHealthStatus>(r.HealthStatus, out var st) ? st : LotHealthStatus.Optimo,
            MoistureThresholdPct = (decimal)r.MoistureThresholdPct,
            CameraCode = r.CameraCode,
            SensorCode = r.SensorCode,
            RecommendedAction = r.RecommendedAction,
            BoundaryGeoJson = r.BoundaryGeoJson,
            LastReadingAt = r.UpdatedAtUtc
        }).ToList();
    }

    public async Task SaveAlertsCacheAsync(IEnumerable<FieldAlertDto> alerts)
    {
        var db = await GetDbAsync();
        await db.DeleteAllAsync<CachedFieldAlert>();
        var rows = alerts.Select(a => new CachedFieldAlert
        {
            Id = a.Id,
            LandLotId = a.LandLotId,
            LandLotName = a.LandLotName ?? "Lote",
            CropName = a.CropName ?? "Cultivo",
            Title = a.Title,
            Description = a.Description,
            Severity = a.Severity.ToString(),
            Status = a.Status.ToString(),
            SoilMoisturePct = a.SoilMoisturePct.HasValue ? (double)a.SoilMoisturePct.Value : null,
            TemperatureC = a.TemperatureC.HasValue ? (double)a.TemperatureC.Value : null,
            TechnicianNotes = a.TechnicianNotes,
            CreatedAtUtc = a.CreatedAt
        });
        await db.InsertAllAsync(rows);
    }

    public async Task<List<FieldAlertDto>> GetCachedAlertsAsync()
    {
        var db = await GetDbAsync();
        var rows = await db.Table<CachedFieldAlert>().OrderByDescending(x => x.CreatedAtUtc).ToListAsync();
        return rows.Select(r => new FieldAlertDto
        {
            Id = r.Id,
            LandLotId = r.LandLotId,
            LandLotName = r.LandLotName,
            CropName = r.CropName,
            Title = r.Title,
            Description = r.Description,
            Severity = Enum.TryParse<AlertSeverity>(r.Severity, out var sv) ? sv : AlertSeverity.Alta,
            Status = Enum.TryParse<AlertStatus>(r.Status, out var st) ? st : AlertStatus.Pendiente,
            SoilMoisturePct = r.SoilMoisturePct.HasValue ? (decimal)r.SoilMoisturePct.Value : null,
            TemperatureC = r.TemperatureC.HasValue ? (decimal)r.TemperatureC.Value : null,
            TechnicianNotes = r.TechnicianNotes,
            CreatedAt = r.CreatedAtUtc
        }).ToList();
    }

    public async Task SavePendingInspectionAsync(PendingInspection inspection)
    {
        var db = await GetDbAsync();
        await db.InsertAsync(inspection);
    }

    public async Task<List<PendingInspection>> GetPendingInspectionsAsync()
    {
        var db = await GetDbAsync();
        return await db.Table<PendingInspection>().OrderByDescending(x => x.CreatedAtUtc).ToListAsync();
    }

    public async Task<int> GetPendingCountAsync()
    {
        var db = await GetDbAsync();
        return await db.Table<PendingInspection>().Where(x => x.SyncStatus == "Pendiente").CountAsync();
    }

    public async Task<(int Synced, int Failed, string Message)> SyncPendingAsync(IApiClientService api, CancellationToken ct = default)
    {
        var db = await GetDbAsync();
        var pending = await db.Table<PendingInspection>().Where(x => x.SyncStatus == "Pendiente").ToListAsync();
        if (pending.Count == 0)
            return (0, 0, "No hay inspecciones pendientes por sincronizar.");

        var synced = 0;
        var failed = 0;

        foreach (var item in pending)
        {
            HsvSummaryDto? hsv = null;
            if (!string.IsNullOrWhiteSpace(item.HsvJson))
            {
                try { hsv = JsonSerializer.Deserialize<HsvSummaryDto>(item.HsvJson, JsonOptions); }
                catch (JsonException) { }
            }

            var res = await api.DiagnoseAsync(new DiagnoseRequestDto
            {
                LandLotId = item.LandLotId,
                CropName = item.CropName,
                SymptomsText = item.SymptomsText,
                DurationText = item.DurationText,
                Hsv = hsv,
                ImageUrl = item.ImagePath
            }, ct);

            if (res.Success && res.Data is not null)
            {
                item.SyncStatus = "Sincronizada";
                item.ResultTitle = res.Data.AiResultTitle;
                item.ResultDetail = res.Data.AiResultDetail;
                item.LatencyMs = res.Data.Metrics.LatencyMs;
                item.EstimatedTokenSavingsPct = (double)res.Data.Metrics.EstimatedTokenSavingsPct;
                item.SyncedAtUtc = DateTime.UtcNow;
                await db.UpdateAsync(item);
                synced++;
            }
            else
            {
                failed++;
                if (res.IsOffline) break;
            }
        }

        var msg = failed == 0
            ? $"Se sincronizaron {synced} inspecciones con OPlenty.Api."
            : $"Sincronizadas: {synced} · Pendientes por falta de conexión: {pending.Count - synced}.";
        return (synced, failed, msg);
    }
}
