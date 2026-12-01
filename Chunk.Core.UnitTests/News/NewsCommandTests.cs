using Chunk.Core.News;
using Moq;

namespace Chunk.Core.UnitTests.News;

public class NewsCommandTests
{
    private readonly Mock<IHackerNewsService> _hackerNews = new();
    private readonly NewsCommand _command;

    public NewsCommandTests()
    {
        _command = new NewsCommand(_hackerNews.Object);
    }

    [Fact]
    public async Task ExecuteAsync_ListsNumberedLinkedStories()
    {
        _hackerNews.Setup(h => h.GetTopStoriesAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new NewsStory(1, "Show HN: <Tool> & friends", "https://a.test", 100, 20),
            new NewsStory(2, "Ask HN: Why?", "https://news.ycombinator.com/item?id=2", 50, 7)
        ]);

        var reply = (await _command.ExecuteAsync(string.Empty, CancellationToken.None)).Text;

        Assert.Equal(
            "*Top stories on Hacker News*\n" +
            "1. <https://a.test|Show HN: &lt;Tool&gt; &amp; friends> · 100 points · <https://news.ycombinator.com/item?id=1|20 comments>\n" +
            "2. <https://news.ycombinator.com/item?id=2|Ask HN: Why?> · 50 points · <https://news.ycombinator.com/item?id=2|7 comments>",
            reply);
    }

    [Fact]
    public async Task ExecuteAsync_NoStories_SaysSo()
    {
        _hackerNews.Setup(h => h.GetTopStoriesAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var reply = (await _command.ExecuteAsync(string.Empty, CancellationToken.None)).Text;

        Assert.Contains("didn't return any stories", reply);
    }
}
