using System;
using System.IO;
using System.Threading.Tasks;
using ExamData;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace ConsoleApp12;

internal class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        string dataFolder = Path.Combine(builder.Environment.ContentRootPath, "Data");
        Directory.CreateDirectory(dataFolder);

        var store = new ExamStore(Path.Combine(dataFolder, "exams.db"));
        await store.InitializeAsync();
        builder.Services.AddSingleton(store);
        var protection = builder.Services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dataFolder, "keys")));
        if (OperatingSystem.IsWindows())
            protection.ProtectKeysWithDpapi();
        builder.Services.AddRazorPages();

        var app = builder.Build();
        app.UseStaticFiles();
        app.MapRazorPages();
        app.MapGet("/", () => Microsoft.AspNetCore.Http.Results.Redirect("/Results"));
        app.Run();
    }
}
