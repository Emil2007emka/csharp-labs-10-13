using Microsoft.Maui.Hosting;
using Microsoft.Maui.Controls.Hosting;

namespace ConsoleApp13;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        return builder.Build();
    }
}
