using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OPlenty.Mobile.Models;
using OPlenty.Mobile.Services;

namespace OPlenty.Mobile.ViewModels;

public partial class AccountViewModel(
    IApiClientService api,
    ILocalDatabaseService localDb,
    SessionService session) : ObservableObject
{
    public ObservableCollection<PendingInspection> Inspections { get; } = new();

    [ObservableProperty] private string _fullName = "Técnico de Campo";
    [ObservableProperty] private string _email = "tecnico@tufinca.com";
    [ObservableProperty] private string _roleLabel = "Técnico";
    [ObservableProperty] private string _initials = "TC";
    [ObservableProperty] private string _farmContext = "Finca La Esperanza · Santo Domingo de Los Tsáchilas · 27,4 ha";
    [ObservableProperty] private string _apiUrl = string.Empty;
    [ObservableProperty] private int _pendingCount;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _syncMessage = string.Empty;

    [RelayCommand]
    public async Task LoadAsync()
    {
        var u = session.CurrentUser;
        if (u is not null)
        {
            FullName = u.FullName;
            Email = u.Email;
            RoleLabel = u.Role.ToString();
            Initials = u.Initials;
        }
        FarmContext = $"{session.FarmName} · {session.FarmLocation} · 27,4 ha";
        ApiUrl = session.ApiBaseUrl;

        var items = await localDb.GetPendingInspectionsAsync();
        Inspections.Clear();
        foreach (var i in items) Inspections.Add(i);
        PendingCount = items.Count(i => i.IsPending);
        session.PendingSyncCount = PendingCount;
    }

    [RelayCommand]
    private void SaveApiUrl()
    {
        if (!string.IsNullOrWhiteSpace(ApiUrl))
        {
            session.ApiBaseUrl = ApiUrl.Trim();
            SyncMessage = $"URL de API guardada: {session.ApiBaseUrl}";
        }
    }

    [RelayCommand]
    private async Task SyncPendingAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var (_, _, msg) = await localDb.SyncPendingAsync(api);
            SyncMessage = msg;
            await LoadAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        session.Token = null;
        await Shell.Current.GoToAsync("//login");
    }
}
