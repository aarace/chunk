using Chunk.Core.Commands;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Chunk.Core.UnitTests.Commands;

public class CommandServiceTests
{
    private readonly Mock<IBotCommand> _weather = new();
    private readonly Mock<IPatternBotCommand> _dice = new();
    private readonly CommandService _service;

    public CommandServiceTests()
    {
        _weather.SetupGet(c => c.Name).Returns("weather");
        _weather.SetupGet(c => c.Usage).Returns("weather <zip or city>");
        _weather.SetupGet(c => c.Description).Returns("the weather");
        _weather.SetupGet(c => c.Category).Returns(CommandCategory.NewsWeather);
        _dice.SetupGet(c => c.Name).Returns("roll");
        _dice.SetupGet(c => c.Usage).Returns("<count>d<sides>");
        _dice.SetupGet(c => c.Description).Returns("roll dice");
        _dice.SetupGet(c => c.Category).Returns(CommandCategory.Fun);
        _dice.Setup(c => c.Matches("2d6")).Returns(true);
        _service = new CommandService([_weather.Object, _dice.Object], NullLogger<CommandService>.Instance);
    }

    [Theory]
    [InlineData("hello there")]
    [InlineData("!")]
    [InlineData("! weather")]
    [InlineData("")]
    public async Task HandleAsync_NotACommand_ReturnsNull(string text)
    {
        Assert.Null(await _service.HandleAsync(text, CancellationToken.None));
    }

    [Fact]
    public async Task HandleAsync_KnownCommand_PassesArgsAndReturnsReply()
    {
        _weather.Setup(c => c.ExecuteAsync("02025", It.IsAny<CancellationToken>())).ReturnsAsync("sunny");

        var reply = (await _service.HandleAsync("  !Weather   02025 ", CancellationToken.None))?.Text;

        Assert.Equal("sunny", reply);
    }

    [Fact]
    public async Task HandleAsync_NoArgs_PassesEmptyArgs()
    {
        _weather.Setup(c => c.ExecuteAsync("", It.IsAny<CancellationToken>())).ReturnsAsync("usage");

        Assert.Equal("usage", (await _service.HandleAsync("!weather", CancellationToken.None))?.Text);
    }

    [Fact]
    public async Task HandleAsync_UnknownCommand_SuggestsHelp()
    {
        var reply = (await _service.HandleAsync("!bogus", CancellationToken.None))?.Text;

        Assert.Contains("`!bogus`", reply);
        Assert.Contains("`!help`", reply);
    }

    [Fact]
    public async Task HandleAsync_Help_ListsRegisteredCommands()
    {
        var reply = (await _service.HandleAsync("!help", CancellationToken.None))?.Text;

        Assert.Contains("`!weather <zip or city>`: the weather", reply);
        Assert.Contains("`!help`", reply);
    }

    [Fact]
    public async Task HandleAsync_Help_GroupsByCategoryInDisplayOrder()
    {
        var other = new Mock<IBotCommand>();
        other.SetupGet(c => c.Name).Returns("aaa");
        other.SetupGet(c => c.Usage).Returns("aaa");
        other.SetupGet(c => c.Description).Returns("uncategorized");
        other.SetupGet(c => c.Category).Returns("Misc");
        var service = new CommandService([_dice.Object, other.Object, _weather.Object], NullLogger<CommandService>.Instance);

        var reply = (await service.HandleAsync("!help", CancellationToken.None))?.Text;

        Assert.Equal(
            "*Here's what I can do:*\n" +
            "\n*News/Weather*\n• `!weather <zip or city>`: the weather\n" +
            "\n*Fun*\n• `!<count>d<sides>`: roll dice\n" +
            "\n*Misc*\n• `!aaa`: uncategorized\n" +
            "\n`!help`: show this list",
            reply);
    }

    [Fact]
    public async Task HandleAsync_CommandThrows_ReturnsFriendlyError()
    {
        _weather.Setup(c => c.ExecuteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("boom"));

        var reply = (await _service.HandleAsync("!weather 02025", CancellationToken.None))?.Text;

        Assert.Contains("Something went wrong", reply);
    }

    [Fact]
    public async Task HandleAsync_PatternMatch_PassesNameAsArgs()
    {
        _dice.Setup(c => c.ExecuteAsync("2d6", It.IsAny<CancellationToken>())).ReturnsAsync("rolled");

        Assert.Equal("rolled", (await _service.HandleAsync("!2d6", CancellationToken.None))?.Text);
    }

    [Fact]
    public async Task HandleAsync_ExactNameOnPatternCommand_PassesArgs()
    {
        _dice.Setup(c => c.ExecuteAsync("1d20", It.IsAny<CancellationToken>())).ReturnsAsync("rolled");

        Assert.Equal("rolled", (await _service.HandleAsync("!roll 1d20", CancellationToken.None))?.Text);
    }
}
