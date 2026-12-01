using System;
using Android.App;
using Android.Runtime;
using Microsoft.Maui;
using Microsoft.Maui.Hosting;

namespace ConsoleApp13;

[Application]
public class MainApplication : MauiApplication
{
    public MainApplication(IntPtr handle, JniHandleOwnership ownership) : base(handle, ownership)
    {
    }

    // При запуске Android создаёт приложение через MauiProgram.
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
