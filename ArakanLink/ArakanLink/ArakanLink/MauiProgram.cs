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

            builder.Services.AddSingleton<DocumentRegexParser>();
            builder.Services.AddSingleton<SmartCardOcrMapper>();
            builder.Services.AddSingleton<MauiOcrService>();
            builder.Services.AddSingleton<ImagePickerService>();

            builder.Services.AddTransient<ScannerViewModel>();
            builder.Services.AddTransient<ScannerCapturePage>();
            builder.Services.AddTransient<OcrReviewViewModel>();
            builder.Services.AddTransient<OcrReviewPage>();
            builder.Services.AddTransient<SearchDashboardViewModel>();
            builder.Services.AddTransient<SearchDashboardPage>();
            builder.Services.AddTransient<DataToolsPage>();

            return builder.Build();
        }
    }
}
