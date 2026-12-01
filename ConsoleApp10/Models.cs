using System;
using System.Collections.Generic;

namespace ConsoleApp10;

// Тикер хранит историю цен и результат последнего сравнения.
internal class Ticker
{
    public int Id { get; set; }
    public string Symbol { get; set; } = "";
    public List<Price> Prices { get; set; } = new();
    public TodaysCondition? Condition { get; set; }
}

// Одна запись цены соответствует одной торговой сессии.
internal class Price
{
    public int Id { get; set; }
    public int TickerId { get; set; }
    public DateOnly Date { get; set; }
    public decimal Value { get; set; }
}

// Состояние цены хранится отдельно для каждого тикера.
internal class TodaysCondition
{
    public int Id { get; set; }
    public int TickerId { get; set; }
    public string State { get; set; } = "";
}
