using System.Globalization;
using System.Text.RegularExpressions;
using Chunk.Core.Commands;

namespace Chunk.Core.Stocks;

public partial class StockCommand : IBotCommand
{
    public const int MaxSymbols = 5;

    private readonly IStockService _stocks;

    public StockCommand(IStockService stocks)
    {
        _stocks = stocks;
    }

    public string Name => "stock";
    public string Usage => "stock <ticker> [more tickers]";
    public string Category => CommandCategory.Info;
    public string Description => $"current price and today's change, up to {MaxSymbols} tickers";

    public async Task<BotReply> ExecuteAsync(string args, CancellationToken cancellationToken)
    {
        if (!_stocks.IsConfigured)
        {
            return "Stock quotes aren't set up yet (missing `FINNHUB_API_KEY`).";
        }

        var symbols = args
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.TrimStart('$').ToUpperInvariant())
            .Distinct()
            .ToList();
        if (symbols.Count == 0 || symbols.Any(s => !SymbolPattern().IsMatch(s)))
        {
            return $"Usage: `{CommandService.Prefix}{Usage}`, e.g. `{CommandService.Prefix}stock AAPL MSFT`";
        }
        if (symbols.Count > MaxSymbols)
        {
            return $"I can look up {MaxSymbols} tickers at a time.";
        }

        var quotes = await Task.WhenAll(symbols.Select(s => _stocks.GetQuoteAsync(s, cancellationToken)));
        return string.Join("\n", symbols.Select((s, i) => quotes[i] is { } q ? Format(q) : $"*{s}*: no quote found"));
    }

    private static string Format(StockQuote q)
    {
        var inv = CultureInfo.InvariantCulture;
        var name = q.CompanyName is null ? string.Empty : $" {q.CompanyName}";
        var (emoji, sign) = q.Change >= 0 ? ("📈", "+") : ("📉", "-");
        return string.Create(inv,
            $"{emoji} *{q.Symbol}*{name} · ${q.Price:N2} {sign}{Math.Abs(q.Change):N2} ({sign}{Math.Abs(q.ChangePercent):N2}%)");
    }

    // Letters/digits with an optional class or exchange suffix, e.g. BRK.B.
    [GeneratedRegex(@"^[A-Z0-9]{1,10}([.\-][A-Z0-9]{1,4})?$")]
    private static partial Regex SymbolPattern();
}
