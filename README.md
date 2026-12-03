# Chunk

A Slack bot that answers `!commands` in DMs and channels over Socket Mode (no public URL needed). Says "hey you guys!!!!!" in `#bot-testing` when it comes online.

## Commands

**News/Weather**
- `!news`: top 5 Hacker News stories with links
- `!weather <zip or city>`: current conditions, sunrise/sunset, and 3-day forecast ([Open-Meteo](https://open-meteo.com))

**Info**
- `!stock <tickers>`: price and today's change for up to 5 US tickers, e.g. `!stock AAPL MSFT`
- `!time`: local time in Boston and Los Angeles
- `!wiki <topic>`: first sentence of the Wikipedia article, with a link

**TV/Movies**
- `!rt <movie or link>`: Rotten Tomatoes scores, e.g. `The Terminator (1984) 90% 🍅 89% 🍿`; up to 3 options if ambiguous

**Fun**
- `!goonies`: random Goonies quote
- `!<count>d<sides>`: roll up to 5 dice, e.g. `!2d6` (d4, d6, d8, d10, d12, d20, d100)
- `!truffleshuffle`: do the truffle shuffle

`!help` lists these in Slack. Mentions work too: `@Chunk weather 02025`.

## Slack app setup

Create the app at api.slack.com/apps with Socket Mode on:

- Bot scopes: `chat:write`, `im:history`, `channels:history`, `groups:history`, `mpim:history`, `app_mentions:read`
- Bot events: `message.im`, `message.channels`, `message.groups`, `message.mpim`, `app_mention`
- App Home: Messages tab on, "Allow users to send messages" checked
- App-level token with `connections:write`

`/invite @Chunk` into any channel it should use.

## Configuration

| Setting | Value |
|---|---|
| `SLACK_BOT_TOKEN` | Bot token (`xoxb-…`) |
| `SLACK_APP_TOKEN` | App-level token (`xapp-…`) |
| `FINNHUB_API_KEY` | Optional. Free key from [finnhub.io](https://finnhub.io/register) for `!stock` |
| `SLACK_STARTUP_CHANNEL` | Optional. Startup greeting channel (default `#bot-testing`; empty disables) |

Local dev uses user secrets:

```
dotnet user-secrets --project Chunk.Worker set SLACK_BOT_TOKEN xoxb-...
dotnet user-secrets --project Chunk.Worker set SLACK_APP_TOKEN xapp-...
dotnet run --project Chunk.Worker
```

## Docker

```
cp .env.example .env   # fill in tokens
docker build -t chunk . && docker rm -f chunk && docker run -d --name chunk --env-file .env --restart unless-stopped chunk && docker image prune -f
```

Run only one instance per Slack app; Socket Mode splits events across connections.

## Adding a command

Implement `IBotCommand` in `Chunk.Core` (pick a `CommandCategory`) and register it in `Chunk.Core/ServiceCollectionExtensions.cs`. `!help` picks it up automatically.
