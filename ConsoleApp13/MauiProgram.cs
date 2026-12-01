using Microsoft.Maui.Hosting;
using Microsoft.Maui.Controls.Hosting;

namespace ConsoleApp13;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        // Регистрируем App как основной класс приложения MAUI.
        builder.UseMauiApp<App>();
        return builder.Build();
    }
}
