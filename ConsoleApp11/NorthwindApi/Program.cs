using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace NorthwindApi;

internal class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        string connection = builder.Configuration.GetConnectionString("Northwind")
            ?? throw new InvalidOperationException("Не указана строка подключения к Northwind.");

        // Регистрируем контекст PostgreSQL для контроллеров API.
        builder.Services.AddDbContext<NorthwindContext>(options => options.UseNpgsql(connection));
        builder.Services.AddControllers();

        var app = builder.Build();
        app.MapControllers();
        app.Run();
    }
}
