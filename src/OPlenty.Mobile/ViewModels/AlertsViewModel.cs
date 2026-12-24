using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OPlenty.Mobile.Models;
using OPlenty.Mobile.Services;
using OPlenty.Shared.Enums;
using OPlenty.Shared.Rules;

namespace OPlenty.Mobile.ViewModels;

public partial class AlertsViewModel(
    IApiClientService api,
    ILocalDatabaseService localDb) : ObservableObject
{
    public ObservableCollection<AlertCardItem> Alerts { get; } = new();

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _isRefreshing;
    [ObservableProperty] private int _criticalCount;
    [ObservableProperty] private int _highCount;
    [ObservableProperty] private int _activeCount;
    [ObservableProperty] private string _statusMessage = string.Empty;

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var res = await api.GetAlertsAsync();
            List<OPlenty.Shared.Dtos.FieldAlertDto> list;
            if (res.Success && res.Data is not null)
            {
                list = res.Data;
                await localDb.SaveAlertsCacheAsync(list);
                StatusMessage = string.Empty;
            }
            else
            {
                list = await localDb.GetCachedAlertsAsync();
                StatusMessage = res.ErrorMessage ?? "Mostrando alertas cacheadas en SQLite.";
            }

            Alerts.Clear();
            foreach (var a in list) Alerts.Add(new AlertCardItem { Dto = a });

            var open = list.Where(a => a.Status.IsOpen()).ToList();
            CriticalCount = open.Count(a => a.Severity == AlertSeverity.Critica);
            HighCount = open.Count(a => a.Severity == AlertSeverity.Alta);
            ActiveCount = open.Count;
        }
        finally
        {
            IsBusy = false;
            IsRefreshing = false;
        }
    }

    [RelayCommand]
    private async Task MarkReviewAsync(AlertCardItem? item)
    {
        if (item is null) return;
        await UpdateStatusAsync(item.Id, AlertStatus.EnRevision);
    }

    [RelayCommand]
    private async Task MarkAttendedAsync(AlertCardItem? item)
    {
        if (item is null) return;
        await UpdateStatusAsync(item.Id, AlertStatus.Atendida);
    }

    private async Task UpdateStatusAsync(int id, AlertStatus status)
    {
        var res = await api.ChangeAlertStatusAsync(id, status, $"Actualizada desde O'Plenty Mobile ({status.ToDisplay()}).");
        if (res.Success)
        {
            StatusMessage = $"Alerta #{id} actualizada a {status.ToDisplay()}.";
            await LoadAsync();
        }
        else
        {
            StatusMessage = res.ErrorMessage ?? "No se pudo actualizar la alerta.";
        }
    }
}
