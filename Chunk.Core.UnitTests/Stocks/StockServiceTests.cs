using System.Net;
using System.Text;
using Chunk.Core.Stocks;
using Moq;

namespace Chunk.Core.UnitTests.Stocks;

public class StockServiceTests
{
    private readonly Dictionary<string, string> _responses = [];
    private readonly List<Uri> _requests = [];
    private readonly StockService _service;

    public StockServiceTests()
    {
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(StockService.ClientName))
            .Returns(() => new HttpClient(new StubHandler(_responses, _requests)) { BaseAddress = new Uri(StockService.BaseUrl) });
        _service = new StockService(factory.Object, new StockSettings("key"));
    }

    [Fact]
    public async Task GetQuoteAsync_MapsQuoteAndCompanyName()
    {
        _responses["/api/v1/quote"] = """{"c":234.56,"d":-1.23,"dp":-0.5217,"h":236,"l":233,"o":235,"pc":235.79,"t":1764700000}""";
        _responses["/api/v1/stock/profile2"] = """{"name":"Apple Inc","ticker":"AAPL","exchange":"NASDAQ NMS - GLOBAL MARKET"}""";

        var quote = await _service.GetQuoteAsync("AAPL", CancellationToken.None);

        Assert.Equal(new StockQuote("AAPL", "Apple Inc", 234.56m, -1.23m, -0.5217m), quote);
        Assert.All(_requests, r => Assert.Equal("?symbol=AAPL", r.Query));
    }

    [Fact]
    public async Task GetQuoteAsync_UnknownSymbol_ReturnsNull()
    {
        _responses["/api/v1/quote"] = """{"c":0,"d":null,"dp":null,"h":0,"l":0,"o":0,"pc":0,"t":0}""";
        _responses["/api/v1/stock/profile2"] = "{}";

        Assert.Null(await _service.GetQuoteAsync("ZZZZZ", CancellationToken.None));
    }

    [Fact]
    public async Task GetQuoteAsync_NoProfile_LeavesNameNull()
    {
        _responses["/api/v1/quote"] = """{"c":10,"d":0,"dp":0}""";
        _responses["/api/v1/stock/profile2"] = "{}";

        Assert.Null((await _service.GetQuoteAsync("SPY", CancellationToken.None))!.CompanyName);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(" ", false)]
    [InlineData("key", true)]
    public void IsConfigured_DependsOnKey(string? key, bool expected)
    {
        Assert.Equal(expected, new StockService(Mock.Of<IHttpClientFactory>(), new StockSettings(key)).IsConfigured);
    }

    private class StubHandler(Dictionary<string, string> responses, List<Uri> requests) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            lock (requests)
            {
                requests.Add(request.RequestUri!);
            }
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responses[request.RequestUri!.AbsolutePath], Encoding.UTF8, "application/json")
            });
        }
    }
}
