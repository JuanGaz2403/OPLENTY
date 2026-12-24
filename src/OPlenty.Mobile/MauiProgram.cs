using Microsoft.Extensions.Logging;
using OPlenty.Mobile.Services;
using OPlenty.Mobile.ViewModels;
using OPlenty.Mobile.Views;

namespace OPlenty.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Servicios
        builder.Services.AddSingleton<SessionService>();
        builder.Services.AddSingleton<IApiClientService, ApiClientService>();
        builder.Services.AddSingleton<ILocalDatabaseService, LocalDatabaseService>();
        builder.Services.AddSingleton<IHsvAnalyzerService, HsvAnalyzerService>();

        // ViewModels
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<RecoverViewModel>();
        builder.Services.AddTransient<DashboardViewModel>();
        builder.Services.AddTransient<MapViewModel>();
        builder.Services.AddTransient<DiagnosticViewModel>();
        builder.Services.AddTransient<AssistantViewModel>();
        builder.Services.AddTransient<AlertsViewModel>();
        builder.Services.AddTransient<AccountViewModel>();

        // Shell y páginas
        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<RecoverPage>();
        builder.Services.AddTransient<DashboardPage>();
        builder.Services.AddTransient<MapPage>();
        builder.Services.AddTransient<DiagnosticPage>();
        builder.Services.AddTransient<AssistantPage>();
        builder.Services.AddTransient<AlertsPage>();
        builder.Services.AddTransient<AccountPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
