using Chunk.Core.Commands;
using Chunk.Core.Gifs;

namespace Chunk.Core.UnitTests.Gifs;

public class TruffleShuffleCommandTests
{
    private readonly TruffleShuffleCommand _command = new();

    private Task<BotReply> RunAsync() => _command.ExecuteAsync(string.Empty, CancellationToken.None);

    [Fact]
    public async Task ExecuteAsync_BuildsUpToGif()
    {
        var first = await RunAsync();
        var second = await RunAsync();
        var third = await RunAsync();

        Assert.Equal(new BotReply("come on..."), first);
        Assert.Equal(new BotReply("COME ON!"), second);
        Assert.Equal(TruffleShuffleCommand.GifUrl, third.ImageUrl);
    }

    [Fact]
    public async Task ExecuteAsync_AfterGif_StartsOver()
    {
        for (var i = 0; i < 3; i++)
        {
            await RunAsync();
        }

        Assert.Equal(new BotReply("come on..."), await RunAsync());
        Assert.Equal(new BotReply("COME ON!"), await RunAsync());
        Assert.Equal(TruffleShuffleCommand.GifUrl, (await RunAsync()).ImageUrl);
    }

    [Fact]
    public async Task ExecuteAsync_ConcurrentUses_EveryThirdIsGif()
    {
        var replies = await Task.WhenAll(Enumerable.Range(0, 300).Select(_ => Task.Run(RunAsync)));

        Assert.Equal(100, replies.Count(r => r.ImageUrl is not null));
        Assert.Equal(100, replies.Count(r => r.Text == "come on..."));
        Assert.Equal(100, replies.Count(r => r.Text == "COME ON!"));
    }
}
