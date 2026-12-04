namespace PrestaLibrosApp.Services;

public static class ApiConfig
{
    private const bool UsarNube = true;
    private const string UrlNube = "https://prestalibros-api.onrender.com/";

    public static string BaseUrl => UsarNube
        ? UrlNube
        : DeviceInfo.Platform == DevicePlatform.Android
            ? "http://10.0.2.2:5180/"
            : "http://localhost:5180/";
}
