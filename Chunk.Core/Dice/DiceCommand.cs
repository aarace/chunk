using System.Text.RegularExpressions;
using Chunk.Core.Commands;

namespace Chunk.Core.Dice;

public partial class DiceCommand : IPatternBotCommand
{
    public const int MaxDice = 5;
    public static readonly IReadOnlyList<int> SupportedSides = [4, 6, 8, 10, 12, 20, 100];

    private static readonly string[] CountWords = ["zero", "one", "two", "three", "four", "five"];

    private readonly Random _random;

    public DiceCommand(Random? random = null)
    {
        _random = random ?? Random.Shared;
    }

    public string Name => "roll";
    public string Usage => "<count>d<sides>";
    public string Category => CommandCategory.Fun;
    public string Description =>
        $"roll up to {MaxDice} dice, e.g. `{CommandService.Prefix}2d6` or `{CommandService.Prefix}1d20` " +
        $"(sides: {string.Join(", ", SupportedSides)})";

    public bool Matches(string name) => DicePattern().IsMatch(name);

    public Task<BotReply> ExecuteAsync(string args, CancellationToken cancellationToken)
    {
        var match = DicePattern().Match(args.Trim());
        if (!match.Success)
        {
            return Task.FromResult<BotReply>(
                $"Usage: `{CommandService.Prefix}{Usage}`, e.g. `{CommandService.Prefix}2d6` or `{CommandService.Prefix}1d20`");
        }

        var countText = match.Groups["count"].Value;
        if (!int.TryParse(countText.Length == 0 ? "1" : countText, out var count) || count is < 1 or > MaxDice)
        {
            return Task.FromResult<BotReply>($"I can roll between 1 and {MaxDice} dice at a time.");
        }

        if (!int.TryParse(match.Groups["sides"].Value, out var sides) || !SupportedSides.Contains(sides))
        {
            return Task.FromResult<BotReply>(
                $"I don't have a d-{match.Groups["sides"].Value}. Try one of: {string.Join(", ", SupportedSides.Select(s => $"d{s}"))}.");
        }

        var rolls = Enumerable.Range(0, count).Select(_ => _random.Next(1, sides + 1));
        return Task.FromResult<BotReply>(
            $"rolling {CountWords[count]} d-{sides}: {string.Join(", ", rolls.Select(r => $"`{r}`"))}");
    }

    [GeneratedRegex(@"^(?<count>\d*)d(?<sides>\d+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DicePattern();
}
