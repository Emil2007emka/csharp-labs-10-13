using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace StockClient;

internal class Program
{
    static async Task Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        while (true)
        {
            Console.Write("Введите тикер, Enter — выход: ");
            string? symbol = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(symbol))
                return;

            try
            {
                Console.WriteLine(await RequestPriceAsync(symbol));
            }
            catch (Exception error) when (error is SocketException || error is IOException)
            {
                Console.WriteLine("Не удалось получить ответ. Проверьте, запущен ли StockServer.");
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Сервер не ответил вовремя.");
            }
        }
    }

    static async Task<string> RequestPriceAsync(string symbol)
    {
        // Ограничиваем общее время подключения и обмена с сервером.
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var client = new TcpClient();
        await client.ConnectAsync("127.0.0.1", 5111, timeout.Token);

        using NetworkStream stream = client.GetStream();
        var encoding = new UTF8Encoding(false);
        using var writer = new StreamWriter(stream, encoding, leaveOpen: true) { AutoFlush = true };
        using var reader = new StreamReader(stream, encoding, leaveOpen: true);
        // В одном соединении отправляем строку с тикером и читаем одну строку ответа.
        await writer.WriteLineAsync(symbol.AsMemory(), timeout.Token);
        return await reader.ReadLineAsync(timeout.Token) ?? "Сервер закрыл соединение.";
    }
}
