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
| Optional timing log for each proxy | `PluralKit__Bot__LogProxyTiming` (default `false`) | Logs how long each stage took. See below. |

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

## Measuring proxy speed

Set `PluralKit__Bot__LogProxyTiming=true`. Each proxied message then logs one line like:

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
