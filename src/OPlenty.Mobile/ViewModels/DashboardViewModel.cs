using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OPlenty.Mobile.Models;
using OPlenty.Mobile.Services;

namespace OPlenty.Mobile.ViewModels;

public partial class DashboardViewModel(
    IApiClientService api,
    ILocalDatabaseService localDb,
    SessionService session) : ObservableObject
{
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-EC");

    public ObservableCollection<LotCardItem> Lots { get; } = new();

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _isRefreshing;
    [ObservableProperty] private bool _isOnline = true;
    [ObservableProperty] private string _connectionBadgeText = "Online · API conectada";
    [ObservableProperty] private string _connectionBgHex = "#E6F4EA";
    [ObservableProperty] private string _connectionTextHex = "#1B6E43";

    [ObservableProperty] private string _avgMoistureText = "46 %";
    [ObservableProperty] private string _avgTempText = "27,3 °C";
    [ObservableProperty] private string _weatherCondition = "Soleado";
    [ObservableProperty] private string _weatherDetail = "Viento 12 km/h · Lluvia 0 %";
    [ObservableProperty] private string _priorityTitle = "Hoy, prioriza el agua";
    [ObservableProperty] private string _priorityMessage = "Actualiza para consultar la recomendación diaria.";
    [ObservableProperty] private bool _showPriorityBanner;
    [ObservableProperty] private int _pendingSyncCount;
    [ObservableProperty] private string _statusNotice = string.Empty;

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            PendingSyncCount = await localDb.GetPendingCountAsync();
            session.PendingSyncCount = PendingSyncCount;

            var res = await api.GetDashboardSummaryAsync();
            if (res.Success && res.Data is not null)
            {
                var s = res.Data;
                session.FarmName = s.Farm.Name;
                session.FarmLocation = s.Farm.Location;
                IsOnline = true;
                ConnectionBadgeText = "Online · API conectada";
                ConnectionBgHex = "#E6F4EA";
                ConnectionTextHex = "#1B6E43";
                StatusNotice = string.Empty;

                AvgMoistureText = $"{s.AvgSoilMoisturePct.ToString("0.#", Es).Replace('.', ',')} %";
                AvgTempText = $"{s.AvgTemperatureC.ToString("0.#", Es).Replace('.', ',')} °C";
                WeatherCondition = s.Weather.Condition;
                WeatherDetail = $"Viento {s.Weather.WindSpeedKmh:0} km/h · Lluvia {s.Weather.RainProbabilityPct} %";

                ShowPriorityBanner = s.PriorityBanner is not null;
                if (s.PriorityBanner is not null)
                {
                    PriorityTitle = s.PriorityBanner.Title;
                    PriorityMessage = s.PriorityBanner.Message;
                }

                Lots.Clear();
                foreach (var l in s.Lots) Lots.Add(new LotCardItem { Dto = l });
                await localDb.SaveLotsCacheAsync(s.Lots);
            }
            else
            {
                IsOnline = false;
                ConnectionBadgeText = "Offline · Caché SQLite";
                ConnectionBgHex = "#FEF3C7";
                ConnectionTextHex = "#B45309";
                StatusNotice = res.ErrorMessage ?? "Modo sin conexión activo.";

                var cached = await localDb.GetCachedLotsAsync();
                Lots.Clear();
                foreach (var l in cached) Lots.Add(new LotCardItem { Dto = l });
                if (cached.Count > 0)
                {
                    var withReadings = cached.Where(x => x.SoilMoisturePct.HasValue).ToList();
                    if (withReadings.Count > 0)
                    {
                        AvgMoistureText = $"{withReadings.Average(x => x.SoilMoisturePct!.Value).ToString("0.#", Es).Replace('.', ',')} %";
                        AvgTempText = $"{withReadings.Average(x => x.TemperatureC ?? 0).ToString("0.#", Es).Replace('.', ',')} °C";
                    }
                }
            }
        }
        finally
        {
            IsBusy = false;
            IsRefreshing = false;
        }
    }

    [RelayCommand]
    private async Task OpenLotDiagnosticAsync(LotCardItem? lot)
    {
        if (lot is not null) session.PreselectedLotId = lot.Id;
        await Shell.Current.GoToAsync("//diagnostic");
    }

    [RelayCommand]
    private Task GoToMapAsync() => Shell.Current.GoToAsync("//map");

    [RelayCommand]
    private Task GoToAssistantAsync() => Shell.Current.GoToAsync("//assistant");
}
