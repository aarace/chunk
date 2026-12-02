namespace Chunk.Core.Weather;

public record WeatherLocation(string Name, string? Region, string? CountryCode, double Latitude, double Longitude);

public record CurrentConditions(
    double TemperatureF,
    double FeelsLikeF,
    int HumidityPercent,
    int WeatherCode,
    double WindMph,
    double GustMph);

/// <param name="Sunrise">Local time; null when the sun doesn't rise or set that day (polar day or night).</param>
public record DailyForecast(
    DateOnly Date,
    int WeatherCode,
    double HighF,
    double LowF,
    int? PrecipitationChancePercent,
    TimeOnly? Sunrise = null,
    TimeOnly? Sunset = null);

public record WeatherReport(WeatherLocation Location, CurrentConditions Current, IReadOnlyList<DailyForecast> Daily);
