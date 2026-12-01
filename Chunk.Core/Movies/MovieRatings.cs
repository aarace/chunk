namespace Chunk.Core.Movies;

/// <param name="Url">The movie's Rotten Tomatoes page.</param>
/// <param name="Tomatometer">Critics score percent, or null when there aren't enough reviews.</param>
/// <param name="Popcornmeter">Audience score percent, or null when there aren't enough ratings.</param>
public record MovieRatings(string Title, int? Year, string Url, int? Tomatometer, int? Popcornmeter)
{
    /// <summary>Rotten Tomatoes calls a Tomatometer of 60% or higher "fresh".</summary>
    public const int FreshThreshold = 60;
}
