namespace Chunk.Core.Commands;

public static class CommandCategory
{
    public const string NewsWeather = "News/Weather";
    public const string Info = "Info";
    public const string TvMovies = "TV/Movies";
    public const string Fun = "Fun";

    /// <summary>Order categories appear in <c>!help</c>; any others follow alphabetically.</summary>
    public static readonly IReadOnlyList<string> DisplayOrder = [NewsWeather, Info, TvMovies, Fun];
}
