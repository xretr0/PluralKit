# Getting started with this bot

This bot is a self-hosted fork of [PluralKit](https://pluralkit.me) that proxies a little faster. It works like
PluralKit, with two differences: it's run by a private person rather than the PluralKit team, and its command prefix is
**`spp;`** instead of `pk;`.

Please don't ask the PluralKit team for help with this bot; they don't run it. Ask the person who runs it instead.

## Adding the bot to a server

Ask the bot for its invite link with `spp;invite`, or ask the person who runs it. You need the Manage Server permission
to add it.

## Moving your system over from PluralKit

1. In a DM with the official PluralKit, run `pk;export`. It sends you a file with your system.
2. In a DM with this bot, run `spp;import` and attach that file (or paste its link).
3. Check it worked with `spp;system` and `spp;member list`.

Your members, proxy tags, groups and switch history come along. Importing doesn't change anything on the official
PluralKit. If you keep using both bots, see the next section.

New to PluralKit altogether? Start with `spp;system new`, then follow [PluralKit's getting started
guide](https://pluralkit.me/start), typing `spp;` wherever it says `pk;`.

## Servers that have both bots

If a server has the official PluralKit and this bot, and your proxy tags are set up on both, **both bots will proxy your
messages**. To avoid that, turn off proxying for that server on one of them by running this in the server:

- `pk;proxy off` to stop the official PluralKit proxying there, or
- `spp;proxy off` to stop this bot.

`proxy on` turns it back on. This only affects the server you run it in.

## What's different from the official PluralKit

- **Faster:** the original message disappears right after the proxied one appears, instead of a second later.
- **No web dashboard, no public API and no system webhooks** (`spp;system webhook`). Use commands to edit your system.
- **Avatars need a lasting link.** Setting an avatar by attaching an image only works for about a day, because the bot
  can't re-host images and Discord's attachment links expire. Use a link to an image hosted somewhere permanent.
  Avatars imported from PluralKit keep linking to PluralKit's image host.
- **Member and group limits** can only be raised by the person who runs the bot.
- **System recovery** (if you lose your Discord account) is done by the person who runs the bot, and only works if you
  saved your token from `spp;token`.

## Your data

See [how this bot handles your data](privacy.md).