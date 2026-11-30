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

            // una sola sesion y una sola base local para toda la app
            builder.Services.AddSingleton<SesionActual>();
            builder.Services.AddSingleton<BaseLocal>();

            // el que le pega el token a cada peticion
            builder.Services.AddTransient<AuthHandler>();

            // cliente para todo lo que pide token
            builder.Services.AddHttpClient<ApiService>(c =>
            {
                c.BaseAddress = new Uri(ApiConfig.BaseUrl);
                c.Timeout = TimeSpan.FromSeconds(15);
            }).AddHttpMessageHandler<AuthHandler>();

            // cliente del login: va sin AuthHandler porque todavia no hay token
            builder.Services.AddHttpClient<AuthService>(c =>
            {
                c.BaseAddress = new Uri(ApiConfig.BaseUrl);
                c.Timeout = TimeSpan.FromSeconds(15);
            });

            // pantallas y sus ViewModels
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
