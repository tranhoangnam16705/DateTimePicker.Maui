using CommunityToolkit.Maui;
using DateTimePickerControl.Pages;
using Microsoft.Extensions.Logging;

namespace DateTimePickerControl;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            // Required for CT.Maui Popup (View-based API in v14.x)
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf",  "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Register pages for DI / Shell navigation
        builder.Services.AddTransient<ExamplePage>();

#if DEBUG
        // Microsoft.Extensions.Logging.Debug removed from MAUI 10 implicit deps —
        // use the built-in debug output handler instead.
        builder.Logging.SetMinimumLevel(LogLevel.Debug);
#endif

        return builder.Build();
    }
}
