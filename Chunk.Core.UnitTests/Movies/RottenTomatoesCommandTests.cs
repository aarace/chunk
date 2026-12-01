using Chunk.Core.Movies;
using Moq;

namespace Chunk.Core.UnitTests.Movies;

public class RottenTomatoesCommandTests
{
    private static readonly MovieRatings Terminator = new("The Terminator", 1984, "https://www.rottentomatoes.com/m/terminator", 90, 89);

    private readonly Mock<IRottenTomatoesService> _service = new();
    private readonly RottenTomatoesCommand _command;

    public RottenTomatoesCommandTests()
    {
        _command = new RottenTomatoesCommand(_service.Object);
    }

    [Fact]
    public async Task ExecuteAsync_NoArgs_ReturnsUsage()
    {
        var reply = (await _command.ExecuteAsync(" ", CancellationToken.None)).Text;

        Assert.StartsWith("Usage:", reply);
        _service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_SingleMatch_FormatsFreshMovie()
    {
        _service.Setup(s => s.SearchAsync("the terminator", 3, It.IsAny<CancellationToken>())).ReturnsAsync([Terminator]);

        var reply = (await _command.ExecuteAsync("the terminator", CancellationToken.None)).Text;

        Assert.Equal("<https://www.rottentomatoes.com/m/terminator|The Terminator> (1984) 90% 🍅 89% 🍿", reply);
    }

    [Fact]
    public async Task ExecuteAsync_MultipleMatches_ListsEach()
    {
        _service.Setup(s => s.SearchAsync("terminator", 3, It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new MovieRatings("Terminator 3: Rise of the Machines", 2003, "https://rt.test/m/t3", 70, 46),
            new MovieRatings("Terminator Genisys", 2015, "https://rt.test/m/genisys", 26, 52),
            new MovieRatings("The Russian Terminator", null, "https://rt.test/m/russian", null, null)
        ]);

        var reply = (await _command.ExecuteAsync("terminator", CancellationToken.None)).Text;

        Assert.Equal(
            "A few movies match:\n" +
            "<https://rt.test/m/t3|Terminator 3: Rise of the Machines> (2003) 70% 🍅 46% 🍿\n" +
            "<https://rt.test/m/genisys|Terminator Genisys> (2015) 26% 👎 52% 🍿\n" +
            "<https://rt.test/m/russian|The Russian Terminator> -- -- 🍿",
            reply);
    }

    [Fact]
    public async Task ExecuteAsync_FreshThresholdIsSixtyPercent()
    {
        _service.Setup(s => s.SearchAsync(It.IsAny<string>(), 3, It.IsAny<CancellationToken>())).ReturnsAsync(
            [Terminator with { Tomatometer = 60 }]);

        Assert.Contains("60% 🍅", (await _command.ExecuteAsync("x", CancellationToken.None)).Text);

        _service.Setup(s => s.SearchAsync(It.IsAny<string>(), 3, It.IsAny<CancellationToken>())).ReturnsAsync(
            [Terminator with { Tomatometer = 59 }]);

        Assert.Contains("59% 👎", (await _command.ExecuteAsync("x", CancellationToken.None)).Text);
    }

    [Fact]
    public async Task ExecuteAsync_EscapesTitleForSlack()
    {
        _service.Setup(s => s.SearchAsync(It.IsAny<string>(), 3, It.IsAny<CancellationToken>())).ReturnsAsync(
            [Terminator with { Title = "Tom & Jerry <Uncut>" }]);

        var reply = (await _command.ExecuteAsync("tom and jerry", CancellationToken.None)).Text;

        Assert.Contains("|Tom &amp; Jerry &lt;Uncut&gt;>", reply);
    }

    [Fact]
    public async Task ExecuteAsync_NoMatches_SaysSo()
    {
        _service.Setup(s => s.SearchAsync("asdfgh", 3, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var reply = (await _command.ExecuteAsync("asdfgh", CancellationToken.None)).Text;

        Assert.Contains("couldn't find", reply);
    }

    [Theory]
    [InlineData("<https://www.rottentomatoes.com/m/terminator>")]
    [InlineData("<https://www.rottentomatoes.com/m/terminator|rottentomatoes.com/m/terminator>")]
    [InlineData("https://rottentomatoes.com/m/terminator/reviews?type=top_critics")]
    public async Task ExecuteAsync_Link_LooksUpMoviePage(string args)
    {
        _service.Setup(s => s.GetAsync("m/terminator", It.IsAny<CancellationToken>())).ReturnsAsync(Terminator);

        var reply = (await _command.ExecuteAsync(args, CancellationToken.None)).Text;

        Assert.Equal("<https://www.rottentomatoes.com/m/terminator|The Terminator> (1984) 90% 🍅 89% 🍿", reply);
        _service.Verify(s => s.SearchAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_LinkToMissingMovie_SaysSo()
    {
        _service.Setup(s => s.GetAsync("m/nope", It.IsAny<CancellationToken>())).ReturnsAsync((MovieRatings?)null);

        var reply = (await _command.ExecuteAsync("<https://www.rottentomatoes.com/m/nope>", CancellationToken.None)).Text;

        Assert.Contains("couldn't find", reply);
    }
}
