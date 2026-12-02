using Chunk.Core.Clock;
using Chunk.Core.Commands;
using Chunk.Core.Dice;
using Chunk.Core.Gifs;
using Chunk.Core.Movies;
using Chunk.Core.News;
using Chunk.Core.Quotes;
using Chunk.Core.Stocks;
using Chunk.Core.Weather;
using Chunk.Core.Wiki;
using Microsoft.Extensions.DependencyInjection;

namespace Chunk.Core;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddChunkCore(this IServiceCollection services, string? finnhubApiKey = null)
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

        services.AddSingleton(new StockSettings(finnhubApiKey));
        services.AddHttpClient(StockService.ClientName, c =>
        {
            c.BaseAddress = new Uri(StockService.BaseUrl);
            // Sent as a header rather than a query parameter so it stays out of logged URLs.
            if (!string.IsNullOrWhiteSpace(finnhubApiKey))
            {
                c.DefaultRequestHeaders.Add(StockService.TokenHeader, finnhubApiKey);
            }
        });
        services.AddSingleton<IStockService, StockService>();

        services.AddHttpClient(WikipediaService.ClientName, c =>
        {
            c.BaseAddress = new Uri(WikipediaService.BaseUrl);
            // Wikimedia rejects requests without a descriptive User-Agent.
            c.DefaultRequestHeaders.UserAgent.ParseAdd("ChunkBot/1.0 (Slack bot)");
        });
        services.AddSingleton<IWikipediaService, WikipediaService>();

        services.AddSingleton<IBotCommand, WeatherCommand>();
        services.AddSingleton<IBotCommand, WikiCommand>();
        services.AddSingleton<IBotCommand, StockCommand>();
        services.AddSingleton<IBotCommand, NewsCommand>();
        services.AddSingleton<IBotCommand, RottenTomatoesCommand>();
        services.AddSingleton<IBotCommand>(_ => new DiceCommand());
        services.AddSingleton<IBotCommand, TruffleShuffleCommand>();
        services.AddSingleton<IBotCommand>(_ => new GooniesCommand());
        services.AddSingleton<IBotCommand>(_ => new TimeCommand());

        return services;
    }
}
