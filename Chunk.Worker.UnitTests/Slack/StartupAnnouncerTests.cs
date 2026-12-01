using Chunk.Worker.Slack;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SlackNet;
using SlackNet.WebApi;

namespace Chunk.Worker.UnitTests.Slack;

public class StartupAnnouncerTests
{
    private readonly Mock<IChatApi> _chat = new();
    private readonly Mock<ISlackApiClient> _slack = new();

    public StartupAnnouncerTests()
    {
        _slack.SetupGet(s => s.Chat).Returns(_chat.Object);
    }

    private StartupAnnouncer Create(string? channel)
    {
        var settings = new Dictionary<string, string?>();
        if (channel is not null)
        {
            settings[StartupAnnouncer.ChannelSetting] = channel;
        }
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new StartupAnnouncer(_slack.Object, configuration, NullLogger<StartupAnnouncer>.Instance);
    }

    [Fact]
    public async Task AnnounceAsync_NoSetting_GreetsBotTesting()
    {
        await Create(null).AnnounceAsync(CancellationToken.None);

        _chat.Verify(c => c.PostMessage(
            It.Is<Message>(m => m.Channel == "#bot-testing" && m.Text == "hey you guys!!!!!"),
            It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task AnnounceAsync_ConfiguredChannel_GreetsThatChannel()
    {
        await Create("C123").AnnounceAsync(CancellationToken.None);

        _chat.Verify(c => c.PostMessage(It.Is<Message>(m => m.Channel == "C123"), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task AnnounceAsync_EmptySetting_StaysQuiet()
    {
        await Create("").AnnounceAsync(CancellationToken.None);

        _chat.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AnnounceAsync_PostFails_DoesNotThrow()
    {
        _chat.Setup(c => c.PostMessage(It.IsAny<Message>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("not_in_channel"));

        await Create(null).AnnounceAsync(CancellationToken.None);
    }
}
