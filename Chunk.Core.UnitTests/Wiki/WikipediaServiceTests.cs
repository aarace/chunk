using System.Net;
using System.Text;
using Chunk.Core.Wiki;
using Moq;

namespace Chunk.Core.UnitTests.Wiki;

public class WikipediaServiceTests
{
    private readonly Dictionary<string, string> _responses = [];
    private readonly List<Uri> _requests = [];
    private readonly WikipediaService _service;

    public WikipediaServiceTests()
    {
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(WikipediaService.ClientName))
            .Returns(() => new HttpClient(new StubHandler(_responses, _requests)) { BaseAddress = new Uri(WikipediaService.BaseUrl) });
        _service = new WikipediaService(factory.Object);
    }

    [Fact]
    public async Task LookupAsync_SearchesThenFetchesSummary()
    {
        _responses["/w/rest.php/v1/search/title"] = """{"pages":[{"id":89631,"key":"The_Goonies","title":"The Goonies"}]}""";
        _responses["/api/rest_v1/page/summary/The_Goonies"] = """
            {"type":"standard","title":"The Goonies","extract":"The Goonies is a 1985 American adventure comedy film.",
             "content_urls":{"desktop":{"page":"https://en.wikipedia.org/wiki/The_Goonies"}}}
            """;

        var article = await _service.LookupAsync("goonies", CancellationToken.None);

        Assert.Equal(new WikiArticle("The Goonies", "The Goonies is a 1985 American adventure comedy film.", "https://en.wikipedia.org/wiki/The_Goonies", false), article);
        Assert.Contains("q=goonies", _requests[0].Query);
    }

    [Fact]
    public async Task LookupAsync_Disambiguation_IsFlagged()
    {
        _responses["/w/rest.php/v1/search/title"] = """{"pages":[{"key":"Mercury"}]}""";
        _responses["/api/rest_v1/page/summary/Mercury"] = """{"type":"disambiguation","title":"Mercury","extract":"Mercury most commonly refers to:"}""";

        var article = await _service.LookupAsync("mercury", CancellationToken.None);

        Assert.True(article!.IsDisambiguation);
        Assert.Equal("https://en.wikipedia.org/wiki/Mercury", article.Url);
    }

    [Fact]
    public async Task LookupAsync_NoSearchResults_ReturnsNull()
    {
        _responses["/w/rest.php/v1/search/title"] = """{"pages":[]}""";

        Assert.Null(await _service.LookupAsync("asdfqwerzx", CancellationToken.None));
        Assert.Single(_requests);
    }

    [Fact]
    public async Task LookupAsync_SummaryMissing_ReturnsNull()
    {
        _responses["/w/rest.php/v1/search/title"] = """{"pages":[{"key":"Gone"}]}""";

        Assert.Null(await _service.LookupAsync("gone", CancellationToken.None));
    }

    private class StubHandler(Dictionary<string, string> responses, List<Uri> requests) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            requests.Add(request.RequestUri!);
            return Task.FromResult(responses.TryGetValue(request.RequestUri!.AbsolutePath, out var json)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }
}
