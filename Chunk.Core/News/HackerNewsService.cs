using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace Chunk.Core.News;

public record NewsStory(long Id, string Title, string Url, int Points, int Comments)
{
    public string CommentsUrl => $"https://news.ycombinator.com/item?id={Id}";
}

public interface IHackerNewsService
{
    Task<IReadOnlyList<NewsStory>> GetTopStoriesAsync(int count, CancellationToken cancellationToken);
}

/// <summary>Reads the official Hacker News Firebase API (no key needed).</summary>
public class HackerNewsService : IHackerNewsService
{
    public const string ClientName = "hackernews";
    public const string BaseUrl = "https://hacker-news.firebaseio.com/";

    // Fetch a few spares so dead or deleted items don't leave the list short.
    private const int Spares = 3;

    private readonly IHttpClientFactory _httpClientFactory;

    public HackerNewsService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<IReadOnlyList<NewsStory>> GetTopStoriesAsync(int count, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient(ClientName);
        var ids = await client.GetFromJsonAsync<List<long>>("v0/topstories.json", cancellationToken) ?? [];

        var items = await Task.WhenAll(ids.Take(count + Spares).Select(id =>
            client.GetFromJsonAsync<Item>($"v0/item/{id}.json", cancellationToken)));

        return items
            .Where(i => i is { Deleted: not true, Dead: not true, Title.Length: > 0 })
            .Take(count)
            .Select(i =>
            {
                var story = new NewsStory(i!.Id, i.Title!, string.Empty, i.Score ?? 0, i.Descendants ?? 0);
                // Ask HN and similar posts have no external link; point at the discussion instead.
                return story with { Url = string.IsNullOrEmpty(i.Url) ? story.CommentsUrl : i.Url };
            })
            .ToList();
    }

    private record Item(
        [property: JsonPropertyName("id")] long Id,
        [property: JsonPropertyName("title")] string? Title,
        [property: JsonPropertyName("url")] string? Url,
        [property: JsonPropertyName("score")] int? Score,
        [property: JsonPropertyName("descendants")] int? Descendants,
        [property: JsonPropertyName("deleted")] bool? Deleted,
        [property: JsonPropertyName("dead")] bool? Dead);
}
