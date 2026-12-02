using Chunk.Core.Quotes;

namespace Chunk.Core.UnitTests.Quotes;

public class GooniesCommandTests
{
    [Fact]
    public async Task ExecuteAsync_FormatsQuoteWithCharacter()
    {
        var command = new GooniesCommand(new Random(1));

        var reply = (await command.ExecuteAsync(string.Empty, CancellationToken.None)).Text;

        Assert.Contains(GooniesCommand.Quotes, q => reply == $"> {q.Quote}\n— {q.Character}");
    }

    [Fact]
    public async Task ExecuteAsync_NeverRepeatsBackToBack_AndCoversEveryQuote()
    {
        var command = new GooniesCommand(new Random(42));
        var seen = new HashSet<string>();
        string? previous = null;

        for (var i = 0; i < 500; i++)
        {
            var reply = (await command.ExecuteAsync(string.Empty, CancellationToken.None)).Text;
            Assert.NotEqual(previous, reply);
            seen.Add(reply);
            previous = reply;
        }

        Assert.Equal(GooniesCommand.Quotes.Count, seen.Count);
    }
}
