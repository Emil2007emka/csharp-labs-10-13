using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ConsoleApp10;

internal class Program
{
    static async Task Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("Лабораторная работа №10. Цены акций");
        Console.Write("Введите ваш токен Market Data: ");
        string token = ReadToken();
        if (token.Length == 0)
        {
            Console.WriteLine("Токен не указан.");
            return;
        }

        string dbPath = Path.Combine(AppContext.BaseDirectory, "stocks.db");
        string tickerPath = Path.Combine(AppContext.BaseDirectory, "ticker.txt");
        var repository = new StockRepository(dbPath);

        // Один HttpClient используется для всех запросов.
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var marketData = new MarketDataClient(client);

        try
        {
            await repository.InitializeAsync();
            Console.WriteLine($"База данных: {dbPath}");

            while (true)
            {
                Console.WriteLine("\n1 — Проверить цену по тикеру");
                Console.WriteLine("2 — Загрузить новые тикеры из ticker.txt");
                Console.WriteLine("0 — Выход");
                Console.Write("Выберите действие: ");

                switch (Console.ReadLine()?.Trim())
                {
                    case "1":
                        await CompareAsync(repository, marketData);
                        break;
                    case "2":
                        await LoadListAsync(repository, marketData, tickerPath);
                        break;
                    case "0":
                    case null:
                        return;
                    default:
                        Console.WriteLine("Выберите пункт меню от 0 до 2.");
                        break;
                }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SqliteException or DbUpdateException)
        {
            Console.WriteLine($"Ошибка работы с файлом или базой данных: {error.Message}");
            Environment.ExitCode = 1;
        }
    }

    static async Task CompareAsync(StockRepository repository, MarketDataClient marketData)
    {
        Console.Write("Введите тикер: ");
        string symbol = (Console.ReadLine() ?? "").Trim().ToUpperInvariant();
        if (!IsTicker(symbol))
        {
            Console.WriteLine("Введите тикер, например AAPL.");
            return;
        }

        try
        {
            // Для сравнения сначала запрашиваем свежие данные у сервиса.
            List<Price> prices = await marketData.GetPricesAsync(symbol);
            if (prices.Count > 0)
                await repository.SavePricesAsync(symbol, prices);

            if (prices.Count < 2)
            {
                Console.WriteLine($"{symbol}: Market Data вернул меньше двух дневных цен.");
                return;
            }

        }
        catch (Exception error) when (IsDownloadError(error))
        {
            Console.WriteLine($"{symbol}: {DownloadErrorMessage(error)}");
            return;
        }

        // Текущее состояние берём из таблицы TodaysCondition.
        Ticker? ticker = await repository.FindAsync(symbol);
        if (ticker?.Condition == null)
        {
            Console.WriteLine($"{symbol}: в базе меньше двух торговых сессий, сравнение недоступно.");
            return;
        }

        Price latest = ticker.Prices[0];
        Price previous = ticker.Prices[1];
        Console.WriteLine($"{symbol}: цена {ticker.Condition.State}.");
        Console.WriteLine($"Предыдущая сессия: {previous.Date:dd.MM.yyyy}, {previous.Value:0.00####} USD");
        Console.WriteLine($"Последняя сессия:  {latest.Date:dd.MM.yyyy}, {latest.Value:0.00####} USD");
    }

    static async Task LoadListAsync(StockRepository repository, MarketDataClient marketData, string path)
    {
        if (!File.Exists(path))
        {
            Console.WriteLine("Файл ticker.txt отсутствует рядом с программой.");
            return;
        }

        // Убираем пробелы, некорректные тикеры и повторяющиеся строки.
        string[] symbols = (await File.ReadAllLinesAsync(path))
            .Select(line => line.Trim().ToUpperInvariant())
            .Where(IsTicker)
            .Distinct()
            .ToArray();

        // Ранее обработанные тикеры в списке можно пропустить.
        HashSet<string> checkedSymbols = await repository.GetCheckedSymbolsAsync();
        string[] pending = symbols.Where(symbol => !checkedSymbols.Contains(symbol)).ToArray();
        Console.WriteLine($"Осталось запросить тикеров: {pending.Length}.");
        int processed = 0;

        foreach (string symbol in pending)
        {
            try
            {
                List<Price> prices = await marketData.GetPricesAsync(symbol);
                await repository.SavePricesAsync(symbol, prices);
                if (prices.Count == 0)
                    Console.WriteLine($"{symbol}: Market Data не вернул дневные цены.");
                else
                    Console.WriteLine($"{symbol}: получено дневных цен — {prices.Count}.");

                processed++;
            }
            catch (Exception error) when (IsDownloadError(error))
            {
                Console.WriteLine($"{symbol}: {DownloadErrorMessage(error)}");
                // При проблеме с соединением, токеном или лимитом прерываем загрузку списка.
                if (error is TaskCanceledException ||
                    (error is HttpRequestException requestError && StopLoading(requestError.StatusCode)))
                {
                    Console.WriteLine("Загрузку можно продолжить через пункт 2.");
                    break;
                }
            }
        }

        Console.WriteLine($"Получены ответы Market Data по {processed} из {pending.Length} тикеров.");
    }

    static bool IsTicker(string symbol) => Regex.IsMatch(symbol, @"\A[A-Z0-9][A-Z0-9.\-]{0,14}\z");

    static bool IsDownloadError(Exception error) =>
        error is HttpRequestException or TaskCanceledException or JsonException or InvalidDataException;

    static bool StopLoading(HttpStatusCode? status)
    {
        return status == null || status == HttpStatusCode.Unauthorized ||
            status == HttpStatusCode.PaymentRequired || status == HttpStatusCode.Forbidden ||
            status == HttpStatusCode.TooManyRequests;
    }

    static string DownloadErrorMessage(Exception error)
    {
        if (error is HttpRequestException requestError)
        {
            switch (requestError.StatusCode)
            {
                case HttpStatusCode.TooManyRequests:
                    return "Достигнут лимит запросов Market Data (HTTP 429).";
                case HttpStatusCode.Unauthorized:
                    return "Market Data отклонил токен (HTTP 401).";
                case HttpStatusCode.Forbidden:
                case HttpStatusCode.PaymentRequired:
                    return "Market Data ограничил доступ. Проверьте токен и тариф.";
                case null:
                    return "Не удалось подключиться к Market Data.";
            }
        }

        if (error is TaskCanceledException)
            return "Market Data не ответил вовремя.";

        if (error is JsonException)
            return "Market Data вернул ответ неизвестного формата.";

        return error.Message;
    }

    static string ReadToken()
    {
        if (Console.IsInputRedirected)
            return (Console.ReadLine() ?? "").Trim();

        // Читаем токен посимвольно, чтобы он не отображался в консоли.
        var token = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return token.ToString().Trim();
            }

            if (key.Key == ConsoleKey.Backspace && token.Length > 0)
                token.Length--;
            else if (!char.IsControl(key.KeyChar))
                token.Append(key.KeyChar);
        }
    }
}
