using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace StockServer;

internal class Program
{
    private const int Port = 5111;

    static async Task Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        string fileName = Path.Combine(AppContext.BaseDirectory, "Data", "stocks.db");
        if (!File.Exists(fileName))
        {
            Console.WriteLine("В папке Data нет базы stocks.db из ЛР №10.");
            return;
        }

        using var stop = new CancellationTokenSource();
        // Ctrl+C отменяет ожидание подключения и завершает сервер.
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            stop.Cancel();
        };

        var server = new TcpListener(IPAddress.Loopback, Port);
        try
        {
            server.Start();
            Console.WriteLine($"TCP-сервер слушает 127.0.0.1:{Port}.");
            while (!stop.IsCancellationRequested)
            {
                // Обрабатываем по одному клиенту за раз.
                using TcpClient client = await server.AcceptTcpClientAsync(stop.Token);
                await ReplyAsync(client, fileName, stop.Token);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            Console.WriteLine("Сервер остановлен.");
        }
        catch (SocketException error)
        {
            Console.WriteLine($"Ошибка TCP: {error.Message}");
        }
        finally
        {
            server.Stop();
        }
    }

    static async Task ReplyAsync(TcpClient client, string fileName, CancellationToken stop)
    {
        using NetworkStream stream = client.GetStream();
        var encoding = new UTF8Encoding(false);
        using var reader = new StreamReader(stream, encoding, leaveOpen: true);
        using var writer = new StreamWriter(stream, encoding, leaveOpen: true) { AutoFlush = true };
        // Чтение запроса ограничено тайм-аутом и отменяется при остановке сервера.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));

        try
        {
            // Один запрос и один ответ передаются отдельными строками.
            string? request = await reader.ReadLineAsync(timeout.Token);
            if (request == null)
                return;

            string symbol = request.Trim().ToUpperInvariant();
            string answer = await FindPriceAsync(fileName, symbol, timeout.Token);
            await writer.WriteLineAsync(answer.AsMemory(), timeout.Token);
        }
        catch (SqliteException error)
        {
            Console.WriteLine($"Ошибка SQLite: {error.Message}");
            await writer.WriteLineAsync("Серверу не удалось прочитать базу.");
        }
        catch (IOException error)
        {
            Console.WriteLine($"Соединение прервано: {error.Message}");
        }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested)
        {
            Console.WriteLine("Клиент не завершил запрос вовремя.");
        }
    }

    static async Task<string> FindPriceAsync(string fileName, string symbol, CancellationToken stop)
    {
        if (symbol.Length == 0 || symbol.Length > 32)
            return "Укажите тикер длиной от 1 до 32 символов.";

        await using var db = new StocksContext(fileName);
        // Дата берётся из базы ЛР №10. Выбираем только самую позднюю запись.
        Price? latest = await (
            from price in db.Prices.AsNoTracking()
            join ticker in db.Tickers on price.TickerId equals ticker.Id
            where ticker.Symbol == symbol
            orderby price.Date descending
            select price).FirstOrDefaultAsync(stop);

        if (latest == null)
            return $"{symbol}: котировок в базе нет.";

        string value = latest.Value.ToString("0.00######", CultureInfo.InvariantCulture);
        return $"{symbol}: {value} USD за {latest.Date:dd.MM.yyyy}.";
    }
}
