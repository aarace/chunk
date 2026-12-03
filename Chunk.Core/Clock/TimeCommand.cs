using System.Globalization;
using Chunk.Core.Commands;

namespace Chunk.Core.Clock;

public class TimeCommand : IBotCommand
{
    public static readonly IReadOnlyList<(string City, string TimeZoneId)> Cities =
    [
        ("Boston", "America/New_York"),
        ("Los Angeles", "America/Los_Angeles"),
    ];

    private readonly TimeProvider _clock;

    public TimeCommand(TimeProvider? clock = null)
    {
        _clock = clock ?? TimeProvider.System;
    }

    public string Name => "time";
    public string Usage => "time";
    public string Category => CommandCategory.Info;
    public string Description => $"local time in {string.Join(" and ", Cities.Select(c => c.City))}";

    public Task<BotReply> ExecuteAsync(string args, CancellationToken cancellationToken)
    {
        var now = _clock.GetUtcNow();
        var lines = Cities.Select(c =>
        {
            var local = TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById(c.TimeZoneId));
            // The day matters near midnight, when the two cities can be on different dates.
            return $"🕰️ *{c.City}*: {local.ToString("h:mm tt", CultureInfo.InvariantCulture)} {local.ToString("ddd", CultureInfo.InvariantCulture)}";
        });
        return Task.FromResult<BotReply>(string.Join("\n", lines));
    }
}
