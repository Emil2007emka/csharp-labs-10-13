using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ConsoleApp10;

internal class StockDbContext : DbContext
{
    private readonly string dbPath;

    public StockDbContext(string dbPath)
    {
        this.dbPath = dbPath;
    }

    public DbSet<Ticker> Tickers => Set<Ticker>();
    public DbSet<Price> Prices => Set<Price>();
    public DbSet<TodaysCondition> Conditions => Set<TodaysCondition>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var connection = new SqliteConnectionStringBuilder { DataSource = dbPath, ForeignKeys = true };
        options.UseSqlite(connection.ConnectionString);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Символ тикера должен быть уникальным.
        model.Entity<Ticker>().HasIndex(ticker => ticker.Symbol).IsUnique();
        model.Entity<Ticker>().HasMany(ticker => ticker.Prices)
            .WithOne().HasForeignKey(price => price.TickerId);
        // Для одного тикера возможна только одна цена за торговую дату.
        model.Entity<Price>().HasIndex(price => new { price.TickerId, price.Date }).IsUnique();

        // Связь один к одному создаёт по одному состоянию на тикер.
        model.Entity<TodaysCondition>().ToTable("TodaysCondition");
        model.Entity<Ticker>().HasOne(ticker => ticker.Condition)
            .WithOne().HasForeignKey<TodaysCondition>(condition => condition.TickerId);
    }
}
