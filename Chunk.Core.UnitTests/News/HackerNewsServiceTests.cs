using System.Net;
using System.Text;
using Chunk.Core.News;
using Moq;

namespace Chunk.Core.UnitTests.News;

public class HackerNewsServiceTests
{
    private readonly Dictionary<string, string> _responses = [];
    private readonly HackerNewsService _service;

    public HackerNewsServiceTests()
    {
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(HackerNewsService.ClientName))
            .Returns(() => new HttpClient(new StubHandler(_responses)) { BaseAddress = new Uri(HackerNewsService.BaseUrl) });
        _service = new HackerNewsService(factory.Object);
    }

    [Fact]
    public async Task GetTopStoriesAsync_ReturnsStoriesInRankOrder()
    {
        _responses["/v0/topstories.json"] = "[1,2,3]";
        _responses["/v0/item/1.json"] = """{"id":1,"title":"First","url":"https://a.test","score":100,"descendants":20,"type":"story"}""";
        _responses["/v0/item/2.json"] = """{"id":2,"title":"Ask HN: Second?","score":50,"descendants":7,"type":"story"}""";
        _responses["/v0/item/3.json"] = """{"id":3,"title":"Third","url":"https://c.test","score":10,"type":"job"}""";

        var stories = await _service.GetTopStoriesAsync(5, CancellationToken.None);

        Assert.Equal(
        [
            new NewsStory(1, "First", "https://a.test", 100, 20),
            new NewsStory(2, "Ask HN: Second?", "https://news.ycombinator.com/item?id=2", 50, 7),
            new NewsStory(3, "Third", "https://c.test", 10, 0)
        ], stories);
    }

    [Fact]
    public async Task GetTopStoriesAsync_SkipsDeadDeletedAndMissingItemsAndBackfills()
    {
        _responses["/v0/topstories.json"] = "[1,2,3,4,5]";
        _responses["/v0/item/1.json"] = """{"id":1,"deleted":true}""";
        _responses["/v0/item/2.json"] = """{"id":2,"title":"Dead","dead":true}""";
        _responses["/v0/item/3.json"] = "null";
        _responses["/v0/item/4.json"] = """{"id":4,"title":"Alive","url":"https://d.test","score":1}""";
        _responses["/v0/item/5.json"] = """{"id":5,"title":"Also alive","url":"https://e.test","score":2}""";

        var stories = await _service.GetTopStoriesAsync(2, CancellationToken.None);

        Assert.Equal(["Alive", "Also alive"], stories.Select(s => s.Title));
    }

    private class StubHandler(Dictionary<string, string> responses) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responses[request.RequestUri!.AbsolutePath], Encoding.UTF8, "application/json")
            });
    }
}
