using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace NorthwindClient;

internal class Program
{
    static async Task Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        using var client = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:5112/api/shippers/") };
        while (true)
        {
            Console.WriteLine("\n1 — Список перевозчиков\n2 — Найти по номеру\n3 — Добавить\n4 — Изменить\n5 — Удалить\n0 — Выход");
            Console.Write("Выберите действие: ");
            string? choice = Console.ReadLine()?.Trim();
            try
            {
                switch (choice)
                {
                    case "1":
                        await ListAsync(client);
                        break;
                    case "2":
                        await FindAsync(client);
                        break;
                    case "3":
                        await SaveAsync(client, null);
                        break;
                    case "4":
                        if (ReadId(out short updateId))
                            await SaveAsync(client, updateId);
                        break;
                    case "5":
                        if (ReadId(out short deleteId))
                            await DeleteAsync(client, deleteId);
                        break;
                    case "0":
                    case null:
                        return;
                    default:
                        Console.WriteLine("Выберите пункт от 0 до 5.");
                        break;
                }
            }
            catch (HttpRequestException)
            {
                Console.WriteLine("Не удалось подключиться. Проверьте, запущен ли NorthwindApi.");
            }
            catch (TaskCanceledException)
            {
                Console.WriteLine("Сервер не ответил вовремя.");
            }
        }
    }

    static async Task ListAsync(HttpClient client)
    {
        using HttpResponseMessage response = await client.GetAsync("");
        if (!await CheckResponseAsync(response))
            return;

        // Читаем JSON-ответ как список перевозчиков.
        List<Shipper>? items = await response.Content.ReadFromJsonAsync<List<Shipper>>();
        if (items != null)
        {
            foreach (Shipper item in items)
                Print(item);
        }
    }

    static async Task FindAsync(HttpClient client)
    {
        if (!ReadId(out short id))
            return;

        using HttpResponseMessage response = await client.GetAsync(id.ToString());
        if (!await CheckResponseAsync(response))
            return;

        Shipper? item = await response.Content.ReadFromJsonAsync<Shipper>();
        if (item != null)
            Print(item);
    }

    static async Task SaveAsync(HttpClient client, short? id)
    {
        Console.Write("Название: ");
        string name = (Console.ReadLine() ?? "").Trim();
        Console.Write("Телефон: ");
        string phone = (Console.ReadLine() ?? "").Trim();
        if (name.Length == 0 || name.Length > 40 || phone.Length > 24)
        {
            Console.WriteLine("Название должно содержать от 1 до 40 символов, телефон — до 24.");
            return;
        }

        // POST создаёт новую запись, а PUT обновляет запись по номеру.
        var input = new { companyName = name, phone };
        using HttpResponseMessage response = id.HasValue
            ? await client.PutAsJsonAsync(id.Value.ToString(), input)
            : await client.PostAsJsonAsync("", input);

        if (!await CheckResponseAsync(response))
            return;

        if (id.HasValue)
            Console.WriteLine("Перевозчик изменён.");
        else
        {
            Shipper? item = await response.Content.ReadFromJsonAsync<Shipper>();
            if (item != null)
                Print(item);
        }
    }

    static async Task DeleteAsync(HttpClient client, short id)
    {
        using HttpResponseMessage response = await client.DeleteAsync(id.ToString());
        if (await CheckResponseAsync(response))
            Console.WriteLine("Перевозчик удалён.");
    }

    static bool ReadId(out short id)
    {
        Console.Write("Номер перевозчика: ");
        if (short.TryParse(Console.ReadLine(), out id) && id > 0)
            return true;

        Console.WriteLine("Укажите положительный номер.");
        return false;
    }

    static async Task<bool> CheckResponseAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return true;

        // По коду ответа выводим причину ошибки для пользователя.
        string message = (int)response.StatusCode switch
        {
            400 => "Проверьте введённые данные.",
            404 => "Перевозчик не найден.",
            409 => await response.Content.ReadAsStringAsync(),
            _ => "Проверьте подключение NorthwindApi к базе Northwind."
        };
        Console.WriteLine($"HTTP {(int)response.StatusCode}. {message}");
        return false;
    }

    static void Print(Shipper item)
    {
        Console.WriteLine($"{item.Id}. {item.CompanyName} — {item.Phone}");
    }
}

internal class Shipper
{
    public short Id { get; set; }
    public string CompanyName { get; set; } = "";
    public string? Phone { get; set; }
}
