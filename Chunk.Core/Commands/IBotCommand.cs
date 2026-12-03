namespace Chunk.Core.Commands;

public interface IBotCommand
{
    string Name { get; }
    string Usage { get; }
    string Description { get; }

    /// <summary>Heading this command is listed under in <c>!help</c>; see <see cref="CommandCategory"/>.</summary>
    string Category { get; }
    Task<BotReply> ExecuteAsync(string args, CancellationToken cancellationToken);
}
