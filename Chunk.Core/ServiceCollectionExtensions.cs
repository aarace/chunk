using Chunk.Core.Commands;
using Chunk.Core.Dice;
using Chunk.Core.Gifs;
using Chunk.Core.Movies;
using Chunk.Core.News;
using Chunk.Core.Weather;
using Microsoft.Extensions.DependencyInjection;

namespace Chunk.Core;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddChunkCore(this IServiceCollection services)
    {
        services.AddSingleton<ICommandService, CommandService>();

        services.AddHttpClient(WeatherService.GeocodingClientName,
            c => c.BaseAddress = new Uri("https://geocoding-api.open-meteo.com/"));
        services.AddHttpClient(WeatherService.ForecastClientName,
            c => c.BaseAddress = new Uri("https://api.open-meteo.com/"));
        services.AddSingleton<IWeatherService, WeatherService>();

        services.AddHttpClient(RottenTomatoesService.ClientName, c =>
        {
            c.BaseAddress = new Uri(RottenTomatoesService.BaseUrl);
            c.DefaultRequestHeaders.UserAgent.ParseAdd("ChunkBot/1.0 (Slack bot)");
        });
        services.AddSingleton<IRottenTomatoesService, RottenTomatoesService>();

        services.AddHttpClient(HackerNewsService.ClientName, c => c.BaseAddress = new Uri(HackerNewsService.BaseUrl));
        services.AddSingleton<IHackerNewsService, HackerNewsService>();

        services.AddSingleton<IBotCommand, WeatherCommand>();
        services.AddSingleton<IBotCommand, NewsCommand>();
        services.AddSingleton<IBotCommand, RottenTomatoesCommand>();
        services.AddSingleton<IBotCommand>(_ => new DiceCommand());
        services.AddSingleton<IBotCommand, TruffleShuffleCommand>();

        return services;
    }
}
