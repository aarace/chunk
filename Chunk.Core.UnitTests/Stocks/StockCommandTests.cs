using Chunk.Core.Stocks;
using Moq;

namespace Chunk.Core.UnitTests.Stocks;

public class StockCommandTests
{
    private readonly Mock<IStockService> _stocks = new();
    private readonly StockCommand _command;

    public StockCommandTests()
    {
        _stocks.SetupGet(s => s.IsConfigured).Returns(true);
        _command = new StockCommand(_stocks.Object);
    }

    private async Task<string> RunAsync(string args) => (await _command.ExecuteAsync(args, CancellationToken.None)).Text;

    [Fact]
    public async Task ExecuteAsync_NotConfigured_SaysSo()
    {
        _stocks.SetupGet(s => s.IsConfigured).Returns(false);

        Assert.Contains("FINNHUB_API_KEY", await RunAsync("AAPL"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a ticker!")]
    public async Task ExecuteAsync_BadArgs_ReturnsUsage(string args)
    {
        Assert.StartsWith("Usage:", await RunAsync(args));
        _stocks.Verify(s => s.GetQuoteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_TooManyTickers_SaysLimit()
    {
        Assert.Contains("5 tickers", await RunAsync("A B C D E F"));
    }

    [Fact]
    public async Task ExecuteAsync_FormatsUpAndDownAndUnknown()
    {
        _stocks.Setup(s => s.GetQuoteAsync("AAPL", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StockQuote("AAPL", "Apple Inc", 1234.5m, 12.345m, 1.0m));
        _stocks.Setup(s => s.GetQuoteAsync("BRK.B", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StockQuote("BRK.B", null, 480m, -2.5m, -0.517m));
        _stocks.Setup(s => s.GetQuoteAsync("ZZZZ", It.IsAny<CancellationToken>())).ReturnsAsync((StockQuote?)null);

        var reply = await RunAsync("aapl $brk.b ZZZZ aapl");

        Assert.Equal(
            "📈 *AAPL* Apple Inc · $1,234.50 +12.35 (+1.00%)\n" +
            "📉 *BRK.B* · $480.00 -2.50 (-0.52%)\n" +
            "*ZZZZ*: no quote found",
            reply);
    }
}
