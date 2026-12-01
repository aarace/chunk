using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Chunk.Core.Movies;

/// <summary>
/// Reads Rotten Tomatoes' public search and movie pages. RT has no public API, so this depends on
/// their page markup: the search page's <c>search-page-media-row</c> elements and the movie page's
/// <c>media-scorecard-json</c> and <c>ld+json</c> script blocks.
/// </summary>
public partial class RottenTomatoesService : IRottenTomatoesService
{
    public const string ClientName = "rottentomatoes";
    public const string BaseUrl = "https://www.rottentomatoes.com/";

    private readonly IHttpClientFactory _httpClientFactory;

    public RottenTomatoesService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<IReadOnlyList<MovieRatings>> SearchAsync(string title, int maxResults, CancellationToken cancellationToken)
    {
        var html = await GetPageAsync($"search?search={Uri.EscapeDataString(title)}", cancellationToken)
            ?? throw new InvalidOperationException("Rotten Tomatoes search page was not found.");

        var results = ParseSearchResults(html);
        var exact = results.Where(r => Normalize(r.Title) == Normalize(title)).ToList();
        // An exact title match beats fuzzy ones; several exact matches (remakes) are all ambiguous options.
        var chosen = (exact.Count > 0 ? exact : results).Take(maxResults);

        var movies = await Task.WhenAll(chosen.Select(async r =>
        {
            var page = await GetAsync(PathOf(r.Url), cancellationToken);
            // Search rows are cleaner for title/year (the page's name can differ slightly), so prefer them.
            return page is null
                ? r
                : page with { Title = r.Title, Year = r.Year ?? page.Year };
        }));
        return movies;
    }

    public async Task<MovieRatings?> GetAsync(string moviePath, CancellationToken cancellationToken)
    {
        var html = await GetPageAsync(moviePath, cancellationToken);
        if (html is null)
        {
            return null;
        }

        var scorecard = ScorecardJson().Match(html);
        if (!scorecard.Success)
        {
            return null;
        }

        using var scores = JsonDocument.Parse(scorecard.Groups["json"].Value);
        var tomatometer = ScorePercent(scores.RootElement, "criticsScore");
        var popcornmeter = ScorePercent(scores.RootElement, "audienceScore");

        string? name = null, url = null;
        int? year = null;
        var ldJson = LdJson().Match(html);
        if (ldJson.Success)
        {
            using var movie = JsonDocument.Parse(ldJson.Groups["json"].Value);
            name = StringProp(movie.RootElement, "name");
            url = StringProp(movie.RootElement, "url");
            year = ParseYear(StringProp(movie.RootElement, "dateCreated"));

            // Some pages disambiguate with the year in the name ("The Russian Terminator (1990)") and have no date.
            var suffix = name is null ? Match.Empty : TrailingYear().Match(name);
            if (suffix.Success)
            {
                name = name![..suffix.Index];
                year ??= ParseYear(suffix.Groups["year"].Value);
            }
        }

        return new MovieRatings(
            name ?? moviePath,
            year,
            url ?? BaseUrl + moviePath.TrimStart('/'),
            tomatometer,
            popcornmeter);
    }

    private async Task<string?> GetPageAsync(string path, CancellationToken cancellationToken)
    {
        using var response = await _httpClientFactory.CreateClient(ClientName).GetAsync(path, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    private static List<MovieRatings> ParseSearchResults(string html)
    {
        var section = MovieSection().Match(html);
        if (!section.Success)
        {
            return [];
        }

        var results = new List<MovieRatings>();
        foreach (Match row in SearchRow().Matches(section.Groups["body"].Value))
        {
            var link = TitleLink().Match(row.Groups["body"].Value);
            if (!link.Success)
            {
                continue;
            }

            var attrs = row.Groups["attrs"].Value;
            results.Add(new MovieRatings(
                WebUtility.HtmlDecode(link.Groups["title"].Value.Trim()),
                ParseYear(Attribute(attrs, "release-year")),
                WebUtility.HtmlDecode(link.Groups["url"].Value),
                ParsePercent(Attribute(attrs, "tomatometer-score")),
                null));
        }
        return results;
    }

    private static string PathOf(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.AbsolutePath.TrimStart('/') : url.TrimStart('/');

    /// <summary>Case, punctuation and a leading article don't matter: "the terminator" matches "The Terminator".</summary>
    private static string Normalize(string title)
    {
        var lowered = LeadingArticle().Replace(title.Trim().ToLowerInvariant(), string.Empty);
        var sb = new StringBuilder(lowered.Length);
        foreach (var ch in lowered.Where(char.IsLetterOrDigit))
        {
            sb.Append(ch);
        }
        return sb.ToString();
    }

    private static int? ScorePercent(JsonElement root, string scoreName) =>
        root.TryGetProperty(scoreName, out var score) ? ParsePercent(StringProp(score, "scorePercent")) : null;

    private static string? StringProp(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object
        && element.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static string? Attribute(string attrs, string name)
    {
        var match = Regex.Match(attrs, $@"\b{Regex.Escape(name)}=""(?<value>[^""]*)""");
        return match.Success ? match.Groups["value"].Value : null;
    }

    private static int? ParsePercent(string? value) =>
        int.TryParse(value?.TrimEnd('%'), NumberStyles.None, CultureInfo.InvariantCulture, out var percent) ? percent : null;

    private static int? ParseYear(string? value) =>
        value is { Length: >= 4 } && int.TryParse(value[..4], NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            ? year
            : null;

    [GeneratedRegex(@"<search-page-result\b[^>]*\btype=""movie""[^>]*>(?<body>.*?)</search-page-result>", RegexOptions.Singleline)]
    private static partial Regex MovieSection();

    [GeneratedRegex(@"<search-page-media-row\b(?<attrs>[^>]*)>(?<body>.*?)</search-page-media-row>", RegexOptions.Singleline)]
    private static partial Regex SearchRow();

    [GeneratedRegex(@"<a\b[^>]*\bhref=""(?<url>[^""]+)""[^>]*\bdata-qa=""info-name""[^>]*>(?<title>.*?)</a>", RegexOptions.Singleline)]
    private static partial Regex TitleLink();

    [GeneratedRegex(@"<script\b[^>]*\bid=""media-scorecard-json""[^>]*>(?<json>.*?)</script>", RegexOptions.Singleline)]
    private static partial Regex ScorecardJson();

    [GeneratedRegex(@"<script\b[^>]*\btype=""application/ld\+json""[^>]*>(?<json>.*?)</script>", RegexOptions.Singleline)]
    private static partial Regex LdJson();

    [GeneratedRegex(@"\s*\((?<year>\d{4})\)$")]
    private static partial Regex TrailingYear();

    [GeneratedRegex(@"^(the|a|an)\s+")]
    private static partial Regex LeadingArticle();
}
