using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OPlenty.Mobile.Services;
using OPlenty.Shared.Dtos;

namespace OPlenty.Mobile.ViewModels;

public partial class RecoverViewModel(IApiClientService api) : ObservableObject
{
    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isSubmitted;

    [ObservableProperty]
    private string _resultMessage = "Si el correo corresponde a una cuenta, recibirás las instrucciones para restablecer tu contraseña.";

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [RelayCommand]
    private async Task SendAsync()
    {
        if (IsBusy) return;
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(Email))
        {
            ErrorMessage = "Ingresa tu correo electrónico.";
            return;
        }

        IsBusy = true;
        try
        {
            var res = await api.RecoverAsync(new RecoverRequestDto { Email = Email.Trim() });
            if (res.Success && res.Data is not null)
                ResultMessage = res.Data.Message;
            IsSubmitted = true;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task BackToLoginAsync()
    {
        IsSubmitted = false;
        await Shell.Current.GoToAsync("..");
    }
}
