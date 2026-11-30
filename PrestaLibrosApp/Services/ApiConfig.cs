namespace PrestaLibrosApp.Services;

// A que servidor le habla la app. Se cambia solo aqui.
public static class ApiConfig
{
    // true cuando la API ya este en Render (poner la URL real abajo)
    private const bool UsarNube = false;
    private const string UrlNube = "https://prestalibros-api.onrender.com/";

    public static string BaseUrl => UsarNube
        ? UrlNube
        : DeviceInfo.Platform == DevicePlatform.Android
            ? "http://10.0.2.2:5180/"    // el emulador de Android ve a la PC como 10.0.2.2
            : "http://localhost:5180/";  // Windows
}
