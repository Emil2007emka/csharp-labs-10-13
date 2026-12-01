using System;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace StockServer;

internal class StocksContext : DbContext
{
    private readonly string fileName;

    public StocksContext(string fileName)
    {
        this.fileName = fileName;
    }

    public DbSet<Ticker> Tickers => Set<Ticker>();
    public DbSet<Price> Prices => Set<Price>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        // Открываем файл котировок из ЛР №10 в режиме чтения.
        var connection = new SqliteConnectionStringBuilder
        {
            DataSource = fileName,
            Mode = SqliteOpenMode.ReadOnly
        };
        options.UseSqlite(connection.ConnectionString);
    }
}

internal class Ticker
{
    public int Id { get; set; }
    public string Symbol { get; set; } = "";
}

internal class Price
{
    public int Id { get; set; }
    public int TickerId { get; set; }
    public DateOnly Date { get; set; }
    public decimal Value { get; set; }
}
