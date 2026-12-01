using System;
using System.Collections.Generic;

namespace ConsoleApp10;

internal class Ticker
{
    public int Id { get; set; }
    public string Symbol { get; set; } = "";
    public List<Price> Prices { get; set; } = new();
    public TodaysCondition? Condition { get; set; }
}

internal class Price
{
    public int Id { get; set; }
    public int TickerId { get; set; }
    public DateOnly Date { get; set; }
    public decimal Value { get; set; }
}

internal class TodaysCondition
{
    public int Id { get; set; }
    public int TickerId { get; set; }
    public string State { get; set; } = "";
}
