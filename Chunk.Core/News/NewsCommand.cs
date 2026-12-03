using System.Text;
using Chunk.Core.Commands;

namespace Chunk.Core.News;

public class NewsCommand : IBotCommand
{
    private const int StoryCount = 5;

    private readonly IHackerNewsService _hackerNews;

    public NewsCommand(IHackerNewsService hackerNews)
    {
        _hackerNews = hackerNews;
    }

    public string Name => "news";
    public string Usage => "news";
    public string Category => CommandCategory.NewsWeather;
    public string Description => "top 5 stories on Hacker News";

    public async Task<BotReply> ExecuteAsync(string args, CancellationToken cancellationToken)
    {
        var stories = await _hackerNews.GetTopStoriesAsync(StoryCount, cancellationToken);
        if (stories.Count == 0)
        {
            return "Hacker News didn't return any stories. Try again in a bit.";
        }

        var sb = new StringBuilder("*Top stories on Hacker News*");
        for (var i = 0; i < stories.Count; i++)
        {
            var s = stories[i];
            sb.Append($"\n{i + 1}. <{s.Url}|{EscapeSlack(s.Title)}> · {s.Points} points · <{s.CommentsUrl}|{s.Comments} comments>");
        }
        return sb.ToString();
    }

    private static string EscapeSlack(string text) =>
        text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}
