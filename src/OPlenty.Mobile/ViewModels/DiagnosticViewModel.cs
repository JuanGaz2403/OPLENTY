using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OPlenty.Mobile.Models;
using OPlenty.Mobile.Services;
using OPlenty.Shared.Constants;
using OPlenty.Shared.Dtos;

namespace OPlenty.Mobile.ViewModels;

public partial class DiagnosticViewModel(
    IApiClientService api,
    ILocalDatabaseService localDb,
    IHsvAnalyzerService hsvAnalyzer,
    SessionService session) : ObservableObject
{
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-EC");
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public ObservableCollection<LotCardItem> Lots { get; } = new();
    public List<string> DurationOptions { get; } = ["Hoy mismo", "Desde hace 2 días", "Desde hace 3-5 días", "Más de una semana"];

    [ObservableProperty] private LotCardItem? _selectedLot;
    [ObservableProperty] private string _cropName = "Tomate";
    [ObservableProperty] private string _symptomsText = "Bordes amarillos y manchas en las hojas.";
    [ObservableProperty] private string _durationText = "Desde hace 2 días";
    [ObservableProperty] private string _previewImagePath = "hoja_ejemplo.svg";
    [ObservableProperty] private string _imageFileName = "Sin foto seleccionada (usa cámara, galería o muestra)";
    [ObservableProperty] private HsvSummaryDto? _currentHsv;

    [ObservableProperty] private string _hsvGreenText = "-- %";
    [ObservableProperty] private string _hsvYellowText = "-- %";
    [ObservableProperty] private string _hsvBrownText = "-- %";
    [ObservableProperty] private string _hsvMeanText = "-- °";

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _hasResult;
    [ObservableProperty] private string _resultTitle = string.Empty;
    [ObservableProperty] private string _resultDetail = string.Empty;
    [ObservableProperty] private string _resultEvidence = string.Empty;
    [ObservableProperty] private string _resultSteps = string.Empty;
    [ObservableProperty] private string _metricsText = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private string _engineLabel = OPlentyConstants.AiEngineLabel;

    partial void OnSelectedLotChanged(LotCardItem? value)
    {
        if (value is not null)
            CropName = value.CropName;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        var lotsRes = await api.GetDashboardSummaryAsync();
        List<LotSummaryDto> list;
        if (lotsRes.Success && lotsRes.Data is not null)
        {
            list = lotsRes.Data.Lots;
            await localDb.SaveLotsCacheAsync(list);
        }
        else
        {
            list = await localDb.GetCachedLotsAsync();
        }

        Lots.Clear();
        foreach (var l in list) Lots.Add(new LotCardItem { Dto = l });

        if (Lots.Count > 0)
        {
            var pre = session.PreselectedLotId;
            SelectedLot = (pre.HasValue ? Lots.FirstOrDefault(l => l.Id == pre.Value) : null) ?? Lots.First();
            session.PreselectedLotId = null;
        }
    }

    [RelayCommand]
    private async Task TakePhotoAsync()
    {
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                StatusMessage = "Este dispositivo no tiene cámara disponible. Usa galería o la hoja de ejemplo.";
                return;
            }
            var photo = await MediaPicker.Default.CapturePhotoAsync();
            if (photo is null) return;
            await ProcessPickedPhotoAsync(photo);
        }
        catch (Exception ex)
        {
            StatusMessage = $"No se pudo abrir la cámara: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task PickPhotoAsync()
    {
        try
        {
            var photo = await MediaPicker.Default.PickPhotoAsync();
            if (photo is null) return;
            await ProcessPickedPhotoAsync(photo);
        }
        catch (Exception ex)
        {
            StatusMessage = $"No se pudo seleccionar la imagen: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task UseSampleLeafAsync()
    {
        IsBusy = true;
        try
        {
            var path = await hsvAnalyzer.CreateSampleLeafPngAsync();
            var hsv = await hsvAnalyzer.AnalyzeFileAsync(path);
            ApplyHsv(path, "hoja_ejemplo_skia.png (SkiaSharp)", hsv);
            StatusMessage = "Resumen HSV extraído localmente con SkiaSharp.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ProcessPickedPhotoAsync(FileResult photo)
    {
        IsBusy = true;
        try
        {
            var dest = Path.Combine(FileSystem.AppDataDirectory, $"leaf_{DateTime.UtcNow:yyyyMMdd_HHmmss}.jpg");
            await using (var src = await photo.OpenReadAsync())
            await using (var dst = File.OpenWrite(dest))
                await src.CopyToAsync(dst);

            var hsv = await hsvAnalyzer.AnalyzeFileAsync(dest);
            ApplyHsv(dest, photo.FileName, hsv);
            StatusMessage = $"Foto analizada con SkiaSharp ({hsv.SampledPixels} px muestreados).";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyHsv(string path, string label, HsvSummaryDto hsv)
    {
        PreviewImagePath = path;
        ImageFileName = label;
        CurrentHsv = hsv;
        HsvGreenText = $"{hsv.GreenPct.ToString("0.#", Es)} %";
        HsvYellowText = $"{hsv.YellowPct.ToString("0.#", Es)} %";
        HsvBrownText = $"{hsv.BrownPct.ToString("0.#", Es)} %";
        HsvMeanText = $"{hsv.MeanHue.ToString("0.#", Es)} °";
    }

    [RelayCommand]
    private async Task AnalyzeAsync()
    {
        if (IsBusy || SelectedLot is null) return;
        IsBusy = true;
        StatusMessage = string.Empty;
        try
        {
            if (CurrentHsv is null)
            {
                var sample = await hsvAnalyzer.CreateSampleLeafPngAsync();
                ApplyHsv(sample, "hoja_ejemplo_skia.png (SkiaSharp)", await hsvAnalyzer.AnalyzeFileAsync(sample));
            }

            var req = new DiagnoseRequestDto
            {
                LandLotId = SelectedLot.Id,
                CropName = CropName,
                SymptomsText = SymptomsText,
                DurationText = DurationText,
                Hsv = CurrentHsv,
                ImageUrl = PreviewImagePath
            };

            var res = await api.DiagnoseAsync(req);
            if (res.Success && res.Data is not null)
            {
                var d = res.Data;
                HasResult = true;
                ResultTitle = d.AiResultTitle;
                ResultDetail = d.AiResultDetail;
                ResultEvidence = $"Humedad {d.Evidence.SoilMoisturePct?.ToString("0.#", Es) ?? "s/d"} % · {d.Evidence.TemperatureC?.ToString("0.#", Es) ?? "s/d"} °C";
                ResultSteps = string.Join("\n• ", d.RecommendedSteps.Prepend("Acciones recomendadas:")).Replace("Acciones recomendadas:\n• ", "• ");
                MetricsText = $"{OPlentyConstants.AiEngineLabel}\nLatencia: {d.Metrics.LatencyMs} ms · Ahorro de tokens: ~{d.Metrics.EstimatedTokenSavingsPct:0.#}% ({(d.Metrics.UsedFallback ? "Fallback local" : "Groq Cloud")})";

                // Respaldar también en SQLite como sincronizada.
                await localDb.SavePendingInspectionAsync(new PendingInspection
                {
                    LandLotId = SelectedLot.Id,
                    LandLotName = SelectedLot.Name,
                    CropName = CropName,
                    SymptomsText = SymptomsText,
                    DurationText = DurationText,
                    HsvJson = CurrentHsv is null ? null : JsonSerializer.Serialize(CurrentHsv, JsonOpts),
                    ImagePath = PreviewImagePath,
                    SyncStatus = "Sincronizada",
                    ResultTitle = d.AiResultTitle,
                    ResultDetail = d.AiResultDetail,
                    LatencyMs = d.Metrics.LatencyMs,
                    EstimatedTokenSavingsPct = (double)d.Metrics.EstimatedTokenSavingsPct,
                    SyncedAtUtc = DateTime.UtcNow
                });
                StatusMessage = "Diagnóstico completado y guardado en la nube y SQLite.";
            }
            else
            {
                // Sin conexión → guardar en cola offline SQLite para sincronizar después.
                await localDb.SavePendingInspectionAsync(new PendingInspection
                {
                    LandLotId = SelectedLot.Id,
                    LandLotName = SelectedLot.Name,
                    CropName = CropName,
                    SymptomsText = SymptomsText,
                    DurationText = DurationText,
                    HsvJson = CurrentHsv is null ? null : JsonSerializer.Serialize(CurrentHsv, JsonOpts),
                    ImagePath = PreviewImagePath,
                    SyncStatus = "Pendiente",
                    ResultTitle = "Guardado offline (pendiente de sincronización)",
                    ResultDetail = "Se enviará automáticamente a OPlenty.Api al recuperar conexión."
                });
                session.PendingSyncCount = await localDb.GetPendingCountAsync();

                HasResult = true;
                ResultTitle = "Inspección guardada offline";
                ResultDetail = "No hay conexión con OPlenty.Api. La inspección y su resumen HSV quedaron en la cola local SQLite con estado Pendiente.";
                ResultEvidence = $"Lote: {SelectedLot.Name} · HSV Verde {HsvGreenText} / Amarillo {HsvYellowText}";
                ResultSteps = "• Puedes sincronizarla desde Perfil y Sync cuando tengas cobertura.";
                MetricsText = $"{OPlentyConstants.AiEngineLabel}\nModo offline · Cola SQLite ({session.PendingSyncCount} pendiente/s)";
                StatusMessage = "Guardada offline en SQLite. Sincroniza desde Perfil.";
            }
        }
        finally
        {
            IsBusy = false;
        }
    }
}
