using Chunk.Core.Commands;

namespace Chunk.Core.Gifs;

/// <summary>
/// Makes everyone work for it: "come on...", then "COME ON!", then the GIF, repeating.
/// The count is shared across all users and channels, kept in memory (resets on restart),
/// and relies on this command being registered as a singleton.
/// </summary>
public class TruffleShuffleCommand : IBotCommand
{
    // Direct media URL behind https://tenor.com/bGe6q.gif (that short link resolves to an HTML page).
    // This is Tenor's ~1.9 MB variant; the full-size one is 2.3 MB.
    public const string GifUrl = "https://media.tenor.com/4AnSrqYiR38AAAAd/truffle-shuffle-goonies.gif";

    private long _uses;

    public string Name => "truffleshuffle";
    public string Usage => "truffleshuffle";
    public string Category => CommandCategory.Fun;
    public string Description => "do the truffle shuffle";

    public Task<BotReply> ExecuteAsync(string args, CancellationToken cancellationToken)
    {
        var use = Interlocked.Increment(ref _uses);
        BotReply reply = ((use - 1) % 3) switch
        {
            0 => "come on...",
            1 => "COME ON!",
            _ => new BotReply("Truffle shuffle!", GifUrl)
        };
        return Task.FromResult(reply);
    }
}
