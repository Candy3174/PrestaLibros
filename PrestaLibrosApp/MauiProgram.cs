using Microsoft.Extensions.Logging;
using PrestaLibrosApp.Services;
using PrestaLibrosApp.ViewModels;
using PrestaLibrosApp.Views;

namespace PrestaLibrosApp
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
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            builder.Services.AddSingleton<SesionActual>();
            builder.Services.AddSingleton<BaseLocal>();

            builder.Services.AddTransient<AuthHandler>();

            builder.Services.AddHttpClient<ApiService>(c =>
            {
                c.BaseAddress = new Uri(ApiConfig.BaseUrl);
                c.Timeout = TimeSpan.FromSeconds(15);
            }).AddHttpMessageHandler<AuthHandler>();

            builder.Services.AddHttpClient<AuthService>(c =>
            {
                c.BaseAddress = new Uri(ApiConfig.BaseUrl);
                c.Timeout = TimeSpan.FromSeconds(15);
            });

            builder.Services.AddTransient<LoginViewModel>();
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<LibrosViewModel>();
            builder.Services.AddTransient<LibrosPage>();
            builder.Services.AddTransient<PrestamosViewModel>();
            builder.Services.AddTransient<PrestamosPage>();

            return builder.Build();
        }
    }
}
