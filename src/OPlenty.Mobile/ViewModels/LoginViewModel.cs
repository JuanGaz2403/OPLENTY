using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OPlenty.Mobile.Services;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;

namespace OPlenty.Mobile.ViewModels;

public partial class LoginViewModel(IApiClientService api, SessionService session) : ObservableObject
{
    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _rememberMe = true;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _hidePassword = true;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [RelayCommand]
    private void FillDemo()
    {
        Email = "tecnico@tufinca.com";
        Password = "OPlenty2026!";
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private void TogglePassword() => HidePassword = !HidePassword;

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (IsBusy) return;
        ErrorMessage = string.Empty;

        var email = Email.Trim();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Ingresa tu correo y contraseña.";
            return;
        }

        IsBusy = true;
        try
        {
            var res = await api.LoginAsync(new LoginRequestDto { Email = email, Password = Password });
            if (res.Success && res.Data is { Success: true, User: not null })
            {
                session.CurrentUser = res.Data.User;
                session.Token = res.Data.Token;
                session.IsOnline = true;
                await Shell.Current.GoToAsync("//dashboard");
                return;
            }

            // Respaldo offline para demo en campo sin cobertura.
            if (res.IsOffline &&
                (email.Equals("tecnico@tufinca.com", StringComparison.OrdinalIgnoreCase) ||
                 email.Equals("admin@tufinca.com", StringComparison.OrdinalIgnoreCase)) &&
                Password == "OPlenty2026!")
            {
                var isAdmin = email.StartsWith("admin", StringComparison.OrdinalIgnoreCase);
                session.CurrentUser = new UserDto
                {
                    Id = isAdmin ? 1 : 2,
                    FullName = isAdmin ? "María Rodríguez" : "Técnico de Campo",
                    Email = email,
                    Role = isAdmin ? UserRole.Administrador : UserRole.Tecnico,
                    Initials = isAdmin ? "MR" : "TC"
                };
                session.IsOnline = false;
                await Shell.Current.GoToAsync("//dashboard");
                return;
            }

            ErrorMessage = res.ErrorMessage ?? "Credenciales incorrectas.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task GoToRecoverAsync() => Shell.Current.GoToAsync("recover");
}
