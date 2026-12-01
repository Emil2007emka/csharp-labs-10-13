using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace ConsoleApp10;

internal class StockRepository
{
    private readonly string dbPath;

    public StockRepository(string dbPath)
    {
        this.dbPath = dbPath;
    }

    public async Task InitializeAsync()
    {
        using var db = new StockDbContext(dbPath);
        await db.Database.EnsureCreatedAsync();
    }

    public async Task<Ticker?> FindAsync(string symbol)
    {
        using var db = new StockDbContext(dbPath);
        // Для вывода нужны состояние тикера и две цены с самыми поздними датами.
        return await db.Tickers.AsNoTracking()
            .Include(ticker => ticker.Condition)
            .Include(ticker => ticker.Prices.OrderByDescending(price => price.Date).Take(2))
            .SingleOrDefaultAsync(ticker => ticker.Symbol == symbol);
    }

    public async Task<HashSet<string>> GetCheckedSymbolsAsync()
    {
        using var db = new StockDbContext(dbPath);
        // В таблицу попадают и тикеры, по которым сервис ответил no_data.
        List<string> symbols = await db.Tickers.Select(ticker => ticker.Symbol).ToListAsync();
        return symbols.ToHashSet();
    }

    public async Task SavePricesAsync(string symbol, List<Price> newPrices)
    {
        using var db = new StockDbContext(dbPath);
        // Обновляем цены и состояние тикера в одной транзакции.
        await using var transaction = await db.Database.BeginTransactionAsync();
        Ticker? ticker = await db.Tickers
            .Include(item => item.Prices)
            .Include(item => item.Condition)
            .SingleOrDefaultAsync(item => item.Symbol == symbol);

        if (ticker == null)
        {
            ticker = new Ticker { Symbol = symbol };
            db.Tickers.Add(ticker);
        }

        // При повторной загрузке обновляем цену за ту же дату.
        var savedPrices = ticker.Prices.ToDictionary(price => price.Date);
        foreach (Price price in newPrices)
        {
            if (savedPrices.TryGetValue(price.Date, out Price? saved))
                saved.Value = price.Value;
            else
                ticker.Prices.Add(price);
        }

        // Сравниваем цены двух последних сессий из полной истории тикера.
        Price[] lastTwo = ticker.Prices.OrderByDescending(price => price.Date).Take(2).ToArray();
        if (lastTwo.Length == 2)
        {
            ticker.Condition ??= new TodaysCondition();
            if (lastTwo[0].Value > lastTwo[1].Value)
                ticker.Condition.State = "выросла";
            else if (lastTwo[0].Value < lastTwo[1].Value)
                ticker.Condition.State = "упала";
            else
                ticker.Condition.State = "не изменилась";
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
