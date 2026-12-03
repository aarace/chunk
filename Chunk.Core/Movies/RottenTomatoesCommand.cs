using System.Text;
using System.Text.RegularExpressions;
using Chunk.Core.Commands;

namespace Chunk.Core.Movies;

public partial class RottenTomatoesCommand : IBotCommand
{
    private const int MaxResults = 3;

    private readonly IRottenTomatoesService _rottenTomatoes;

    public RottenTomatoesCommand(IRottenTomatoesService rottenTomatoes)
    {
        _rottenTomatoes = rottenTomatoes;
    }

    public string Name => "rt";
    public string Usage => "rt <movie or Rotten Tomatoes link>";
    public string Category => CommandCategory.TvMovies;
    public string Description => "Rotten Tomatoes Tomatometer and Popcornmeter scores for a movie";

    public async Task<BotReply> ExecuteAsync(string args, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(args))
        {
            return $"Usage: `{CommandService.Prefix}{Usage}`, e.g. `{CommandService.Prefix}rt the terminator`";
        }

        var link = MovieLink().Match(args);
        if (link.Success)
        {
            var movie = await _rottenTomatoes.GetAsync(link.Groups["path"].Value, cancellationToken);
            return movie is null
                ? "I couldn't find that movie on Rotten Tomatoes."
                : Format(movie);
        }

        var movies = await _rottenTomatoes.SearchAsync(args, MaxResults, cancellationToken);
        return movies.Count switch
        {
            0 => $"I couldn't find a movie called \"{args}\" on Rotten Tomatoes.",
            1 => Format(movies[0]),
            _ => new StringBuilder("A few movies match:")
                .AppendJoin(string.Empty, movies.Select(m => "\n" + Format(m)))
                .ToString()
        };
    }

    private static string Format(MovieRatings movie)
    {
        var year = movie.Year is { } y ? $" ({y})" : string.Empty;
        var tomatometer = movie.Tomatometer is { } t
            ? $"{t}% {(t >= MovieRatings.FreshThreshold ? "🍅" : "👎")}"
            : "--";
        var popcornmeter = movie.Popcornmeter is { } p ? $"{p}% 🍿" : "-- 🍿";
        return $"<{movie.Url}|{EscapeSlack(movie.Title)}>{year} {tomatometer} {popcornmeter}";
    }

    private static string EscapeSlack(string text) =>
        text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    // Slack sends links as <url> or <url|label>; pasted bare URLs are accepted too.
    [GeneratedRegex(@"^<?https?://(?:www\.)?rottentomatoes\.com/(?<path>m/[A-Za-z0-9_\-]+)", RegexOptions.IgnoreCase)]
    private static partial Regex MovieLink();
}
