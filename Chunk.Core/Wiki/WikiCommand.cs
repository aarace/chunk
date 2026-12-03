using System.Text.RegularExpressions;
using Chunk.Core.Commands;

namespace Chunk.Core.Wiki;

public partial class WikiCommand : IBotCommand
{
    private readonly IWikipediaService _wikipedia;

    public WikiCommand(IWikipediaService wikipedia)
    {
        _wikipedia = wikipedia;
    }

    public string Name => "wiki";
    public string Usage => "wiki <topic>";
    public string Category => CommandCategory.Info;
    public string Description => "first sentence of the Wikipedia article, with a link";

    public async Task<BotReply> ExecuteAsync(string args, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(args))
        {
            return $"Usage: `{CommandService.Prefix}{Usage}`, e.g. `{CommandService.Prefix}wiki the goonies`";
        }

        var article = await _wikipedia.LookupAsync(args, cancellationToken);
        if (article is null)
        {
            return $"I couldn't find a Wikipedia article for \"{args}\".";
        }

        var link = $"<{article.Url}|{EscapeSlack(article.Title)}>";
        return article.IsDisambiguation
            ? $"*{link}* could mean a few things. Try being more specific."
            : $"*{link}*: {EscapeSlack(FirstSentence(article.Extract))}";
    }

    /// <summary>
    /// Cuts at the first sentence end. A period right after a capital letter isn't treated as an end,
    /// so abbreviations and initials like "U.S." or "John F. Kennedy" stay intact.
    /// </summary>
    public static string FirstSentence(string text)
    {
        var match = SentenceEnd().Match(text);
        return match.Success ? text[..(match.Index + 1)] : text.Trim();
    }

    private static string EscapeSlack(string text) =>
        text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    [GeneratedRegex(@"(?<![A-Z])[.!?](?=\s|$)")]
    private static partial Regex SentenceEnd();
}
