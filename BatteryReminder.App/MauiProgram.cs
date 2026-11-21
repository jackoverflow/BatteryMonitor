using BatteryReminder.App.Data;
using BatteryReminder.App.Services;
using BatteryReminder.Core.Services;
using Microsoft.Extensions.Logging;

namespace BatteryReminder.App;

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
            });

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        builder.Services.AddSingleton<IDatabaseService, DatabaseService>();
        builder.Services.AddSingleton<IReminderStateService, ReminderStateService>();
        builder.Services.AddSingleton<INotificationService, WindowsNotificationService>();

        // Battery Monitor Service Registration:
        // - PRODUCTION: Use MauiBatteryMonitorService (real MAUI Battery API)
        // - DEBUG/TESTING: Use FakeBatteryMonitorService (manual simulation via UI slider)
        // Swap the line below to change implementations:
        builder.Services.AddSingleton<IBatteryMonitorService, MauiBatteryMonitorService>();
        // builder.Services.AddSingleton<IBatteryMonitorService, FakeBatteryMonitorService>();

        return builder.Build();
    }
}