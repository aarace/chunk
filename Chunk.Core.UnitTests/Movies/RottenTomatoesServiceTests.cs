using System.Net;
using System.Text;
using Chunk.Core.Movies;
using Moq;

namespace Chunk.Core.UnitTests.Movies;

public class RottenTomatoesServiceTests
{
    private readonly Dictionary<string, string> _pages = [];
    private readonly List<string> _requests = [];
    private readonly RottenTomatoesService _service;

    public RottenTomatoesServiceTests()
    {
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(RottenTomatoesService.ClientName))
            .Returns(() => new HttpClient(new StubHandler(_pages, _requests)) { BaseAddress = new Uri(RottenTomatoesService.BaseUrl) });
        _service = new RottenTomatoesService(factory.Object);

        _pages["/m/terminator"] = MoviePage("The Terminator", "1984-10-26", "https://www.rottentomatoes.com/m/terminator", "90%", "89%");
        _pages["/m/terminator_2_judgment_day"] = MoviePage("Terminator 2: Judgment Day", "1991-07-03", "https://www.rottentomatoes.com/m/terminator_2_judgment_day", "91%", "95%");
        _pages["/m/terminator_3_rise_of_the_machines"] = MoviePage("Terminator 3: Rise of the Machines", "2003-07-02", "https://www.rottentomatoes.com/m/terminator_3_rise_of_the_machines", "70%", "46%");
        _pages["/m/the_russian_terminator_1990"] = MoviePage("The Russian Terminator", "1990-01-01", "https://www.rottentomatoes.com/m/the_russian_terminator_1990", null, "25%");
    }

    [Fact]
    public async Task SearchAsync_ExactTitleMatch_ReturnsOnlyThatMovie()
    {
        _pages["/search"] = SearchPage(
            Row("The Terminator", "1984", "terminator", "90"),
            Row("Terminator 2: Judgment Day", "1991", "terminator_2_judgment_day", "91"));

        var movies = await _service.SearchAsync("the terminator", 3, CancellationToken.None);

        var movie = Assert.Single(movies);
        Assert.Equal(new MovieRatings("The Terminator", 1984, "https://www.rottentomatoes.com/m/terminator", 90, 89), movie);
        Assert.Contains("/search?search=the%20terminator", _requests[0]);
    }

    [Fact]
    public async Task SearchAsync_LeadingArticleAndPunctuationIgnoredForExactMatch()
    {
        _pages["/search"] = SearchPage(
            Row("Terminator 3: Rise of the Machines", "2003", "terminator_3_rise_of_the_machines", "70"),
            Row("The Terminator", "1984", "terminator", "90"));

        var movies = await _service.SearchAsync("terminator", 3, CancellationToken.None);

        Assert.Equal("The Terminator", Assert.Single(movies).Title);
    }

    [Fact]
    public async Task SearchAsync_NoExactMatch_ReturnsTopResultsInOrder()
    {
        _pages["/search"] = SearchPage(
            Row("Terminator 2: Judgment Day", "1991", "terminator_2_judgment_day", "91"),
            Row("The Russian Terminator", "1990", "the_russian_terminator_1990", ""),
            Row("Terminator 3: Rise of the Machines", "2003", "terminator_3_rise_of_the_machines", "70"),
            Row("The Terminator", "1984", "terminator", "90"));

        var movies = await _service.SearchAsync("termin", 3, CancellationToken.None);

        Assert.Equal(["Terminator 2: Judgment Day", "The Russian Terminator", "Terminator 3: Rise of the Machines"], movies.Select(m => m.Title));
        Assert.Null(movies[1].Tomatometer);
        Assert.Equal(25, movies[1].Popcornmeter);
        Assert.DoesNotContain(_requests, r => r.EndsWith("/m/terminator"));
    }

    [Fact]
    public async Task SearchAsync_IgnoresTvResults()
    {
        _pages["/search"] = SearchPage() + """
            <search-page-result type="tvSeries">
              <search-page-media-row release-year="2008" tomatometer-score="80">
                <a href="https://www.rottentomatoes.com/tv/terminator_the_sarah_connor_chronicles" data-qa="info-name" slot="title">Terminator: The Sarah Connor Chronicles</a>
              </search-page-media-row>
            </search-page-result>
            """;

        Assert.Empty(await _service.SearchAsync("terminator", 3, CancellationToken.None));
    }

    [Fact]
    public async Task GetAsync_ReadsScorecardAndMetadata()
    {
        var movie = await _service.GetAsync("m/terminator", CancellationToken.None);

        Assert.Equal(new MovieRatings("The Terminator", 1984, "https://www.rottentomatoes.com/m/terminator", 90, 89), movie);
    }

    [Fact]
    public async Task GetAsync_YearInNameWithoutDate_MovesYearOutOfTitle()
    {
        _pages["/m/the_russian_terminator_1990"] = MoviePage("The Russian Terminator (1990)", "", "https://www.rottentomatoes.com/m/the_russian_terminator_1990", null, "25%");

        var movie = await _service.GetAsync("m/the_russian_terminator_1990", CancellationToken.None);

        Assert.Equal("The Russian Terminator", movie!.Title);
        Assert.Equal(1990, movie.Year);
    }

    [Fact]
    public async Task GetAsync_MissingPage_ReturnsNull()
    {
        Assert.Null(await _service.GetAsync("m/not_a_movie", CancellationToken.None));
    }

    private static string SearchPage(params string[] rows) => $"""
        <html><body>
        <search-page-result data-qa="search-result" skeleton="panel" type="movie">
          <h2 slot="title">Movies</h2>
          <ul slot="list">{string.Concat(rows)}</ul>
        </search-page-result>
        </body></html>
        """;

    private static string Row(string title, string year, string slug, string score) => $"""
        <search-page-media-row skeleton="panel" release-year="{year}" tomatometer-is-certified="false" tomatometer-score="{score}" tomatometer-sentiment="POSITIVE">
          <a href="https://www.rottentomatoes.com/m/{slug}" class="unset" data-qa="thumbnail-link" slot="thumbnail"><img alt="{title}"></a>
          <a href="https://www.rottentomatoes.com/m/{slug}" class="unset" data-qa="info-name" slot="title">
              {WebUtility.HtmlEncode(title)}
          </a>
        </search-page-media-row>
        """;

    private static string MoviePage(string name, string date, string url, string? critics, string? audience)
    {
        var criticsJson = critics is null
            ? """{"likedCount":0,"ratingCount":0,"title":"Tomatometer"}"""
            : $$"""{"certified":true,"scorePercent":"{{critics}}","sentiment":"POSITIVE","title":"Tomatometer"}""";
        var audienceJson = audience is null
            ? """{"title":"Popcornmeter"}"""
            : $$"""{"averageRating":"4.2","scorePercent":"{{audience}}","sentiment":"POSITIVE","title":"Popcornmeter"}""";
        return $$"""
            <html><head>
            <script type="application/ld+json">{"@context":"http://schema.org","@type":"Movie","name":"{{name}}","dateCreated":"{{date}}","url":"{{url}}"}</script>
            </head><body>
            <script
                id="media-scorecard-json"
                data-json="mediaScorecard"
                type="application/json"
            >
                {"audienceScore":{{audienceJson}},"criticsScore":{{criticsJson}},"description":"..."}
            </script>
            </body></html>
            """;
    }

    private class StubHandler(Dictionary<string, string> pages, List<string> requests) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var uri = request.RequestUri!;
            requests.Add(uri.PathAndQuery);
            return Task.FromResult(pages.TryGetValue(uri.AbsolutePath, out var html)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(html, Encoding.UTF8, "text/html") }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }
}
