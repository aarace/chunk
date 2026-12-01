namespace Chunk.Core.Commands;

/// <summary>
/// A command that can also be invoked by a name pattern rather than its exact name
/// (e.g. <c>!2d6</c> for the dice command). When matched this way, the matched name is
/// passed as the args.
/// </summary>
public interface IPatternBotCommand : IBotCommand
{
    bool Matches(string name);
}
