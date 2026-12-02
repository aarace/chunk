using Chunk.Core.Clock;
using Moq;

namespace Chunk.Core.UnitTests.Clock;

public class TimeCommandTests
{
    private static async Task<string> RunAtAsync(DateTimeOffset utc)
    {
        var clock = new Mock<TimeProvider>();
        clock.Setup(c => c.GetUtcNow()).Returns(utc);
        return (await new TimeCommand(clock.Object).ExecuteAsync(string.Empty, CancellationToken.None)).Text;
    }

    [Fact]
    public async Task ExecuteAsync_Winter_UsesStandardTime()
    {
        var reply = await RunAtAsync(new DateTimeOffset(2026, 12, 2, 20, 42, 0, TimeSpan.Zero));

        Assert.Equal("🕰️ *Boston*: 3:42 PM Wed\n🕰️ *Los Angeles*: 12:42 PM Wed", reply);
    }

    [Fact]
    public async Task ExecuteAsync_Summer_UsesDaylightTime()
    {
        var reply = await RunAtAsync(new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero));

        Assert.Equal("🕰️ *Boston*: 12:00 PM Wed\n🕰️ *Los Angeles*: 9:00 AM Wed", reply);
    }

    [Fact]
    public async Task ExecuteAsync_NearMidnight_ShowsDifferentDays()
    {
        var reply = await RunAtAsync(new DateTimeOffset(2026, 12, 3, 5, 30, 0, TimeSpan.Zero));

        Assert.Equal("🕰️ *Boston*: 12:30 AM Thu\n🕰️ *Los Angeles*: 9:30 PM Wed", reply);
    }
}
