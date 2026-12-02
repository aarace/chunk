using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace Chunk.Core.Stocks;

/// <param name="Change">Change since the previous close, in dollars.</param>
public record StockQuote(string Symbol, string? CompanyName, decimal Price, decimal Change, decimal ChangePercent);

public interface IStockService
{
    /// <summary>False when no API key is configured.</summary>
    bool IsConfigured { get; }

    /// <returns>The quote, or null when the symbol isn't known.</returns>
    Task<StockQuote?> GetQuoteAsync(string symbol, CancellationToken cancellationToken);
}

/// <summary>Quotes from Finnhub (free tier covers US exchanges).</summary>
public class StockService : IStockService
{
    public const string ClientName = "finnhub";
    public const string BaseUrl = "https://finnhub.io/";
    public const string TokenHeader = "X-Finnhub-Token";

    private readonly IHttpClientFactory _httpClientFactory;

    public StockService(IHttpClientFactory httpClientFactory, StockSettings settings)
    {
        _httpClientFactory = httpClientFactory;
        IsConfigured = !string.IsNullOrWhiteSpace(settings.FinnhubApiKey);
    }

    public bool IsConfigured { get; }

    public async Task<StockQuote?> GetQuoteAsync(string symbol, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient(ClientName);
        var escaped = Uri.EscapeDataString(symbol);

        var quoteTask = client.GetFromJsonAsync<QuoteResponse>($"api/v1/quote?symbol={escaped}", cancellationToken);
        var profileTask = client.GetFromJsonAsync<ProfileResponse>($"api/v1/stock/profile2?symbol={escaped}", cancellationToken);
        var quote = await quoteTask;
        var profile = await profileTask;

        // Finnhub answers unknown symbols with zeros and nulls rather than an error.
        if (quote is not { Current: > 0, Change: { } change, ChangePercent: { } percent })
        {
            return null;
        }

        return new StockQuote(symbol, string.IsNullOrWhiteSpace(profile?.Name) ? null : profile.Name, quote.Current, change, percent);
    }

    private record QuoteResponse(
        [property: JsonPropertyName("c")] decimal Current,
        [property: JsonPropertyName("d")] decimal? Change,
        [property: JsonPropertyName("dp")] decimal? ChangePercent);

    private record ProfileResponse([property: JsonPropertyName("name")] string? Name);
}

public record StockSettings(string? FinnhubApiKey);
