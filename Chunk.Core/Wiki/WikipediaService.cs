using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace Chunk.Core.Wiki;

/// <param name="Extract">The article's lead text, plain text.</param>
/// <param name="IsDisambiguation">True when the best match is a "may refer to" page.</param>
public record WikiArticle(string Title, string Extract, string Url, bool IsDisambiguation);

public interface IWikipediaService
{
    /// <returns>The best-matching English Wikipedia article, or null when nothing matches.</returns>
    Task<WikiArticle?> LookupAsync(string query, CancellationToken cancellationToken);
}

/// <summary>English Wikipedia's public REST APIs (no key needed).</summary>
public class WikipediaService : IWikipediaService
{
    public const string ClientName = "wikipedia";
    public const string BaseUrl = "https://en.wikipedia.org/";

    private readonly IHttpClientFactory _httpClientFactory;

    public WikipediaService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<WikiArticle?> LookupAsync(string query, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient(ClientName);

        var search = await client.GetFromJsonAsync<SearchResponse>(
            $"w/rest.php/v1/search/title?q={Uri.EscapeDataString(query)}&limit=1", cancellationToken);
        if (search?.Pages is not [var page, ..])
        {
            return null;
        }

        using var response = await client.GetAsync($"api/rest_v1/page/summary/{Uri.EscapeDataString(page.Key)}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        response.EnsureSuccessStatusCode();

        var summary = await response.Content.ReadFromJsonAsync<SummaryResponse>(cancellationToken)
            ?? throw new InvalidOperationException("Wikipedia returned an empty summary.");
        return new WikiArticle(
            summary.Title,
            summary.Extract ?? string.Empty,
            summary.ContentUrls?.Desktop?.Page ?? $"{BaseUrl}wiki/{Uri.EscapeDataString(page.Key)}",
            summary.Type == "disambiguation");
    }

    private record SearchResponse([property: JsonPropertyName("pages")] List<SearchPage>? Pages);

    private record SearchPage([property: JsonPropertyName("key")] string Key);

    private record SummaryResponse(
        [property: JsonPropertyName("type")] string? Type,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("extract")] string? Extract,
        [property: JsonPropertyName("content_urls")] ContentUrls? ContentUrls);

    private record ContentUrls([property: JsonPropertyName("desktop")] PageUrls? Desktop);

    private record PageUrls([property: JsonPropertyName("page")] string? Page);
}
