namespace Chunk.Core.Movies;

public interface IRottenTomatoesService
{
    /// <summary>
    /// Searches movies by title. Returns just the one movie when the title is an unambiguous match,
    /// otherwise up to <paramref name="maxResults"/> of the top results. Empty when nothing matches.
    /// </summary>
    Task<IReadOnlyList<MovieRatings>> SearchAsync(string title, int maxResults, CancellationToken cancellationToken);

    /// <param name="moviePath">A movie page path such as <c>m/terminator</c>.</param>
    /// <returns>The movie, or null when the page doesn't exist.</returns>
    Task<MovieRatings?> GetAsync(string moviePath, CancellationToken cancellationToken);
}
