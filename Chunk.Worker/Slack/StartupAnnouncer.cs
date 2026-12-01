using SlackNet;
using SlackNet.WebApi;

namespace Chunk.Worker.Slack;

/// <summary>Posts a greeting to a channel once the bot has connected.</summary>
public class StartupAnnouncer
{
    public const string ChannelSetting = "SLACK_STARTUP_CHANNEL";
    public const string DefaultChannel = "#bot-testing";
    public const string Greeting = "hey you guys!!!!!";

    private readonly ISlackApiClient _slack;
    private readonly ILogger<StartupAnnouncer> _logger;
    private readonly string? _channel;

    public StartupAnnouncer(ISlackApiClient slack, IConfiguration configuration, ILogger<StartupAnnouncer> logger)
    {
        _slack = slack;
        _logger = logger;
        // Unset uses the default; set to empty to turn the greeting off (e.g. for local dev).
        _channel = configuration[ChannelSetting] ?? DefaultChannel;
    }

    public async Task AnnounceAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_channel))
        {
            return;
        }

        try
        {
            await _slack.Chat.PostMessage(new Message { Channel = _channel, Text = Greeting }, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A missing channel or missing invite shouldn't keep the bot from running.
            _logger.LogWarning(ex, "Couldn't post startup greeting to {Channel}", _channel);
        }
    }
}
