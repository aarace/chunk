using Chunk.Core.Wiki;
using Moq;

namespace Chunk.Core.UnitTests.Wiki;

public class WikiCommandTests
{
    private readonly Mock<IWikipediaService> _wikipedia = new();
    private readonly WikiCommand _command;

    public WikiCommandTests()
    {
        _command = new WikiCommand(_wikipedia.Object);
    }

    private async Task<string> RunAsync(string args) => (await _command.ExecuteAsync(args, CancellationToken.None)).Text;

    [Fact]
    public async Task ExecuteAsync_NoArgs_ReturnsUsage()
    {
        Assert.StartsWith("Usage:", await RunAsync(" "));
        _wikipedia.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_LinksTitleAndShowsFirstSentence()
    {
        _wikipedia.Setup(w => w.LookupAsync("goonies", It.IsAny<CancellationToken>())).ReturnsAsync(new WikiArticle(
            "The Goonies",
            "The Goonies is a 1985 American adventure comedy film directed by Richard Donner. The film stars Sean Astin.",
            "https://en.wikipedia.org/wiki/The_Goonies",
            false));

        Assert.Equal(
            "*<https://en.wikipedia.org/wiki/The_Goonies|The Goonies>*: The Goonies is a 1985 American adventure comedy film directed by Richard Donner.",
            await RunAsync("goonies"));
    }

    [Fact]
    public async Task ExecuteAsync_Disambiguation_AsksForSpecifics()
    {
        _wikipedia.Setup(w => w.LookupAsync("mercury", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WikiArticle("Mercury", "Mercury most commonly refers to:", "https://en.wikipedia.org/wiki/Mercury", true));

        Assert.Equal(
            "*<https://en.wikipedia.org/wiki/Mercury|Mercury>* could mean a few things. Try being more specific.",
            await RunAsync("mercury"));
    }

    [Fact]
    public async Task ExecuteAsync_NotFound_SaysSo()
    {
        _wikipedia.Setup(w => w.LookupAsync("asdfqwerzx", It.IsAny<CancellationToken>())).ReturnsAsync((WikiArticle?)null);

        Assert.Contains("couldn't find", await RunAsync("asdfqwerzx"));
    }

    [Theory]
    [InlineData("The U.S. Army is the land service. It is big.", "The U.S. Army is the land service.")]
    [InlineData("John F. Kennedy was the 35th president. He was born in 1917.", "John F. Kennedy was the 35th president.")]
    [InlineData("Version 2.0 shipped in 2010! Then more.", "Version 2.0 shipped in 2010!")]
    [InlineData("No ending punctuation", "No ending punctuation")]
    public void FirstSentence_HandlesAbbreviationsAndDecimals(string text, string expected)
    {
        Assert.Equal(expected, WikiCommand.FirstSentence(text));
    }
}
