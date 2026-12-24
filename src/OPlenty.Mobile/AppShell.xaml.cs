using OPlenty.Mobile.Views;

namespace OPlenty.Mobile;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute("recover", typeof(RecoverPage));
        Navigated += OnShellNavigated;
    }

    private void OnShellNavigated(object? sender, ShellNavigatedEventArgs e)
    {
        var loc = CurrentState?.Location.OriginalString ?? string.Empty;
        if (loc.Contains("login", StringComparison.OrdinalIgnoreCase) ||
            loc.Contains("recover", StringComparison.OrdinalIgnoreCase))
        {
            FlyoutBehavior = FlyoutBehavior.Disabled;
            return;
        }

        // En Windows escritorio mantener el riel lateral verde (#122B20) fijo; en móvil usar menú desplegable.
        FlyoutBehavior = DeviceInfo.Idiom == DeviceIdiom.Desktop
            ? FlyoutBehavior.Locked
            : FlyoutBehavior.Flyout;
    }
}
