using System.Text.RegularExpressions;
using Chunk.Core.Dice;

namespace Chunk.Core.UnitTests.Dice;

public class DiceCommandTests
{
    private readonly DiceCommand _command = new(new Random(42));

    [Theory]
    [InlineData("2d6")]
    [InlineData("1d20")]
    [InlineData("D8")]
    [InlineData("9d7")]
    public void Matches_DiceNotation_ReturnsTrue(string name)
    {
        Assert.True(_command.Matches(name));
    }

    [Theory]
    [InlineData("weather")]
    [InlineData("d")]
    [InlineData("2d")]
    [InlineData("2x6")]
    public void Matches_OtherText_ReturnsFalse(string name)
    {
        Assert.False(_command.Matches(name));
    }

    [Theory]
    [InlineData("1d20", "one", 20, 1)]
    [InlineData("2d6", "two", 6, 2)]
    [InlineData("d4", "one", 4, 1)]
    [InlineData("5D100", "five", 100, 5)]
    public async Task ExecuteAsync_ValidRoll_ReturnsRollsInRange(string args, string word, int sides, int count)
    {
        var reply = (await _command.ExecuteAsync(args, CancellationToken.None)).Text;

        Assert.StartsWith($"rolling {word} d-{sides}: ", reply);
        var rolls = Regex.Matches(reply, @"`(\d+)`").Select(m => int.Parse(m.Groups[1].Value)).ToList();
        Assert.Equal(count, rolls.Count);
        Assert.All(rolls, r => Assert.InRange(r, 1, sides));
    }

    [Fact]
    public async Task ExecuteAsync_ManyRolls_CoverEveryFace()
    {
        var seen = new HashSet<int>();
        for (var i = 0; i < 200; i++)
        {
            var reply = (await _command.ExecuteAsync("5d6", CancellationToken.None)).Text;
            foreach (Match m in Regex.Matches(reply, @"`(\d+)`"))
            {
                seen.Add(int.Parse(m.Groups[1].Value));
            }
        }

        Assert.Equal([1, 2, 3, 4, 5, 6], seen.Order());
    }

    [Theory]
    [InlineData("6d6")]
    [InlineData("0d6")]
    [InlineData("99999999999d6")]
    public async Task ExecuteAsync_BadCount_ExplainsLimit(string args)
    {
        var reply = (await _command.ExecuteAsync(args, CancellationToken.None)).Text;

        Assert.Contains("between 1 and 5 dice", reply);
    }

    [Theory]
    [InlineData("1d7")]
    [InlineData("2d1")]
    [InlineData("1d99999999999")]
    public async Task ExecuteAsync_UnsupportedSides_ListsOptions(string args)
    {
        var reply = (await _command.ExecuteAsync(args, CancellationToken.None)).Text;

        Assert.Contains("I don't have a d-", reply);
        Assert.Contains("d20", reply);
    }

    [Theory]
    [InlineData("")]
    [InlineData("lots")]
    public async Task ExecuteAsync_NotDiceNotation_ReturnsUsage(string args)
    {
        var reply = (await _command.ExecuteAsync(args, CancellationToken.None)).Text;

        Assert.StartsWith("Usage:", reply);
    }
}
