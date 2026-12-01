namespace Chunk.Core.Commands;

/// <summary>A reply to post back to chat.</summary>
/// <param name="Text">Message text; also the notification/fallback text when an image is attached.</param>
/// <param name="ImageUrl">Optional image (e.g. a GIF) to display inline with the reply.</param>
public record BotReply(string Text, string? ImageUrl = null)
{
    public static implicit operator BotReply(string text) => new(text);
}
