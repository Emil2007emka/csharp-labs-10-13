using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace ConsoleApp10;

internal class MarketDataClient
{
    private static readonly TimeZoneInfo ExchangeTimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
    private readonly HttpClient client;

    public MarketDataClient(HttpClient client)
    {
        this.client = client;
    }

    public async Task<List<Price>> GetPricesAsync(string symbol)
    {
        // Параметр countback=2 запрашивает две последние дневные свечи.
        string url = "https://api.marketdata.app/v1/stocks/candles/D/"
            + Uri.EscapeDataString(symbol) + "/?countback=2";
        using HttpResponseMessage response = await client.GetAsync(url);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return new List<Price>();

        response.EnsureSuccessStatusCode();
        string json = await response.Content.ReadAsStringAsync();
        return ReadDailyPrices(json);
    }

    private static List<Price> ReadDailyPrices(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("s", out JsonElement status) ||
            status.ValueKind != JsonValueKind.String)
        {
            throw new InvalidDataException("В ответе Market Data нет статуса.");
        }

        if (status.GetString() == "no_data")
            return new List<Price>();

        if (status.GetString() != "ok")
            throw new InvalidDataException("Market Data не подтвердил получение котировок.");

        // Дата, максимум и минимум одной сессии находятся по одному индексу.
        if (!root.TryGetProperty("t", out JsonElement timestamps) || timestamps.ValueKind != JsonValueKind.Array ||
            !root.TryGetProperty("h", out JsonElement highs) || highs.ValueKind != JsonValueKind.Array ||
            !root.TryGetProperty("l", out JsonElement lows) || lows.ValueKind != JsonValueKind.Array ||
            timestamps.GetArrayLength() != highs.GetArrayLength() ||
            timestamps.GetArrayLength() != lows.GetArrayLength())
        {
            throw new InvalidDataException("Дата, максимум и минимум должны быть указаны для каждой сессии.");
        }

        var prices = new List<Price>();
        var dates = new HashSet<DateOnly>();
        for (int i = 0; i < timestamps.GetArrayLength(); i++)
        {
            if (highs[i].ValueKind != JsonValueKind.Number || lows[i].ValueKind != JsonValueKind.Number ||
                !highs[i].TryGetDecimal(out decimal high) || !lows[i].TryGetDecimal(out decimal low) ||
                high < low || low <= 0)
            {
                throw new InvalidDataException("Market Data вернул некорректные максимум или минимум.");
            }

            if (timestamps[i].ValueKind != JsonValueKind.Number ||
                !timestamps[i].TryGetInt64(out long timestamp) ||
                timestamp < 0 || timestamp > DateTimeOffset.MaxValue.ToUnixTimeSeconds())
            {
                throw new InvalidDataException("Market Data вернул некорректную дату сессии.");
            }

            // Дата торговой сессии определяется по часовому поясу биржи.
            DateTimeOffset time = DateTimeOffset.FromUnixTimeSeconds(timestamp);
            var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, ExchangeTimeZone).DateTime);
            if (!dates.Add(date))
                throw new InvalidDataException("Market Data вернул несколько дневных свечей за одну дату.");

            // Как в лабораторной №9, дневная цена — среднее максимума и минимума.
            decimal value = (high + low) / 2m;
            prices.Add(new Price { Date = date, Value = value });
        }

        return prices;
    }
}
