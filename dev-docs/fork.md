# About this fork

This is a fork of [PluralKit](https://github.com/PluralKit/PluralKit) that aims to make proxying feel faster. It follows
upstream closely: every change is small and kept behind a setting where it changes behaviour, so upstream updates merge
cleanly.

**This fork's changes were written with the help of an AI model.** PluralKit doesn't accept AI-generated contributions,
so this fork never submits its changes upstream: updates only flow from PluralKit into the fork. Please don't copy these
changes into pull requests to PluralKit. See [CONTRIBUTING.md](../CONTRIBUTING.md#about-this-fork-and-ai-written-code).

## Changes from upstream

| Change | Setting | Effect |
|---|---|---|
| Proxying uses the sender's roles from the message event instead of fetching the member from Discord again | none | One Discord API round trip less per proxied message (about 50–150 ms). Falls back to the old request, with a warning in the log, if the event has no member data. |
| The wait before deleting the trigger message is configurable | `PluralKit__Bot__ProxyDeleteDelayMs` (`1000` in code, as upstream; `0` in this fork's `docker-compose.yml`, set with `PROXY_DELETE_DELAY_MS` in `.env`) | The original message disappears about a second sooner. The delete still waits until the proxied message is saved. |
| Optional timing log for each proxy | `PluralKit__Bot__LogProxyTiming` (default `false`; `LOG_PROXY_TIMING` in `.env`) | Logs how long each stage took. See below. |
| Reply embeds use nicknames and avatars remembered from recent messages | none | Replies to anyone who spoke in the last 5 minutes need no Discord request (saves about 110 ms). Others are fetched once and remembered for 5 minutes, so a nickname change can take that long to show in reply embeds. |
| Each channel's proxy webhook is kept in Redis for 24 hours | none | The first proxy in a channel after a restart skips the webhook lookup (about 350 ms). If the webhook was deleted, Discord's "Unknown Webhook" error clears it and a new one is found. |
| Its own command prefix | `BOT_PREFIX` in `.env` (default `spp;`) | Doesn't answer `pk;` commands meant for the official PluralKit. |
| Help, errors and limits point to whoever runs the bot, not the PluralKit team | `SUPPORT_CONTACT` in `.env` (completes "For help, ...", e.g. `message @name on Discord`; default "ask the person who runs this bot") | Links to PluralKit's support server, Terms of Service, staff, dashboard and donation pages are replaced; the help footer links to this fork's source, as AGPL requires. See [fork-docs/](../fork-docs/) for the user-facing guide and privacy page. |
| Quieter logs by default | `LOG_LEVEL` (bot, default `Warning`) and `GATEWAY_LOG_LEVEL` (gateway) in `.env` | See [Logs and privacy](#logs-and-privacy). |
| Skipped messages and Discord-side errors are logged | none | Discord errors (5xx, rate limits) and proxy failures hidden by a user's "proxy error messages off" setting are logged at Warning instead of dropped; each reason a message isn't proxied is logged at Debug. |
| The gateway retries its first Redis connection | none | Upstream never retries a failed first connection and then waits forever, so a gateway that started a moment before Redis at boot stayed offline. It now retries every second and exits after 60 s so Docker restarts it. `docker-compose.yml` also has health checks so Redis and Postgres are ready first. |

## Choosing the delete delay

Tested on 2026-12-04 with a self-hosted instance (times in ms after the trigger message was sent):

- Discord delivered the message to the bot after 37–508 ms, and posting the webhook message took Discord another
  200–600 ms (once 2.7 s). The bot's own work was 5–12 ms.
- With a delay of `0`, the original was deleted 130–340 ms after the proxied message appeared: the database save plus
  Discord's delete call.
- Desktop rarely showed the original at all once the bot was warmed up. Phones often showed a brief flicker (original,
  then proxy, then the original disappearing). The server-side timings were the same for both, so this is how the apps
  draw events; a longer delay only keeps the original visible longer.
- No "ghost" originals that stayed visible were seen at `0`.

## Logs and privacy

Upstream PluralKit logs at Debug level by default. At Information and below, its logs include member and group names,
profile changes, linked Discord account IDs, switches (who was fronting when) and message and channel IDs. This fork's
`docker-compose.yml` therefore defaults to:

- **Bot: `Warning`.** Only problems are logged, plus the timing line when `LOG_PROXY_TIMING` is on. Error logs record
  the exception, not the message that caused it.
- **Gateway: `info,gateway::api=warn,gateway::logger=warn`.** Connection status stays visible; the request bodies and
  paths that contain Discord IDs don't.

To debug something, set `LOG_LEVEL=Debug` in `.env` (or for one run: `LOG_LEVEL=Debug docker compose up -d bot`) and
switch it back afterwards. `docker compose logs` keeps a container's logs until the container is recreated.

What the caches keep:

- **Reply author cache:** server nicknames and avatar hashes of people who sent messages in the last 5 minutes, in the
  bot's memory only. Never logged or written to disk; gone on restart.
- **Webhook store:** each channel's proxy webhook ID and token, in Redis, for 24 hours. The token lets anyone holding it
  post in that channel, so don't expose Redis outside the Docker network (the compose file doesn't publish its port).

## Warm-up after a restart

The first proxy after the bot starts is slower (about 0.5 s extra), because it runs everything for the first time:
compiling code and opening the first database and Discord connections. From the second message on, timings are normal.

## Measuring proxy speed

Set `LOG_PROXY_TIMING=true` in `.env` (`PluralKit__Bot__LogProxyTiming=true`). Each proxied message then logs one
line like this, at Warning level so it shows with the default log level:

```
Proxy timing, ms after the trigger was sent: received 45, proxied 260, trigger deleted 530 (bot processing 215)
```

All values are milliseconds after Discord created the trigger message:

- **received**: when the bot started handling it. Includes Discord's delivery time and any clock difference between
  Discord and the host, so keep the host's clock synced (NTP).
- **proxied**: when Discord confirmed the webhook message.
- **trigger deleted**: when Discord confirmed deleting the original (includes `ProxyDeleteDelayMs`). Empty if the delete
  failed.
- **bot processing**: proxied minus received, which is unaffected by clock differences.

Messages proxied by editing in proxy tags are timed from when the message was first sent, so ignore those lines.

Only durations are logged: never message content, message or user IDs, or member names.

Without access to the logs, you can measure from Discord itself: enable Developer Mode, use "Copy Message ID" on the
original and on the proxied message, and compute `(proxied_id >> 22) - (original_id >> 22)` milliseconds.
