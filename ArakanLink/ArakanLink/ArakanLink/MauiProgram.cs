using ArakanLink.Core.Interfaces;
using ArakanLink.Infrastructure.Ocr;
using ArakanLink.Infrastructure.Services;
using ArakanLink.UI;
using ArakanLink.ViewModels;
using Microsoft.Extensions.Logging;
using Plugin.Maui.OCR;

namespace ArakanLink
{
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
                    fonts.AddFont("lucide.ttf", "Icons");
                })
                .UseOcr();

#if DEBUG
            builder.Logging.AddDebug();
#endif
            // Create a fresh instance every time open
            builder.Services.AddSingleton<DocumentRegexParser>();
            builder.Services.AddSingleton<SmartCardOcrMapper>();
            builder.Services.AddSingleton<MauiOcrService>();
            builder.Services.AddSingleton<ImagePickerService>();
            builder.Services.AddSingleton<INavigationService, ShellNavigationService>();

            // Instance is reused across the app lifetime
            builder.Services.AddTransient<CardCapturePage>();
            builder.Services.AddTransient<CardCaptureViewModel>();
            builder.Services.AddTransient<CardReviewPage>();
            builder.Services.AddTransient<CardReviewViewModel>();
            builder.Services.AddTransient<SearchDashboardPage>();
            builder.Services.AddTransient<SearchDashboardViewModel>();
            builder.Services.AddTransient<DataToolsPage>();

            return builder.Build();
        }
    }
}
