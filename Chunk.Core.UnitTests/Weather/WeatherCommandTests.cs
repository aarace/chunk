using Chunk.Core.Weather;
using Moq;

namespace Chunk.Core.UnitTests.Weather;

public class WeatherCommandTests
{
    private readonly Mock<IWeatherService> _weatherService = new();
    private readonly WeatherCommand _command;

    public WeatherCommandTests()
    {
        _command = new WeatherCommand(_weatherService.Object);
    }

    [Fact]
    public async Task ExecuteAsync_NoArgs_ReturnsUsage()
    {
        var reply = (await _command.ExecuteAsync(" ", CancellationToken.None)).Text;

        Assert.StartsWith("Usage:", reply);
        _weatherService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_UnknownLocation_SaysSo()
    {
        _weatherService.Setup(s => s.GetWeatherAsync("Nowhereville", It.IsAny<CancellationToken>()))
            .ReturnsAsync((WeatherReport?)null);

        var reply = (await _command.ExecuteAsync("Nowhereville", CancellationToken.None)).Text;

        Assert.Contains("couldn't find", reply);
    }

    [Fact]
    public async Task ExecuteAsync_FormatsReport()
    {
        var report = new WeatherReport(
            new WeatherLocation("Cohasset", "Massachusetts", "US", 42.24, -70.80),
            new CurrentConditions(50.9, 45.1, 68, 0, 8.2, 20.6),
            [
                new DailyForecast(new DateOnly(2026, 11, 9), 3, 54.8, 43.7, 4, new TimeOnly(6, 35), new TimeOnly(16, 22)),
                new DailyForecast(new DateOnly(2026, 11, 10), 61, 51.0, 39.3, null)
            ]);
        _weatherService.Setup(s => s.GetWeatherAsync("02025", It.IsAny<CancellationToken>())).ReturnsAsync(report);

        var reply = (await _command.ExecuteAsync("02025", CancellationToken.None)).Text;

        Assert.Contains("*Weather for Cohasset, Massachusetts*", reply);
        Assert.Contains(":sunny: Clear, *51°F* (feels like 45°F)", reply);
        Assert.Contains("Humidity 68% · Wind 8 mph, gusts 21 mph\n🌅 6:35 AM · 🌇 4:22 PM\n", reply);
        Assert.Contains("`Mon` :cloud: Overcast, 55° / 44°, 4% precip", reply);
        Assert.Contains("`Tue` :rain_cloud: Light rain, 51° / 39°", reply);
    }

    [Fact]
    public async Task ExecuteAsync_NoSunriseOrSunset_OmitsSunLine()
    {
        var report = new WeatherReport(
            new WeatherLocation("Longyearbyen", "Svalbard", "SJ", 78.2, 15.6),
            new CurrentConditions(10, 0, 80, 3, 5, 10),
            [new DailyForecast(new DateOnly(2026, 12, 3), 3, 12, 5, 10)]);
        _weatherService.Setup(s => s.GetWeatherAsync("Longyearbyen", It.IsAny<CancellationToken>())).ReturnsAsync(report);

        var reply = (await _command.ExecuteAsync("Longyearbyen", CancellationToken.None)).Text;

        Assert.DoesNotContain("🌅", reply);
    }
}
