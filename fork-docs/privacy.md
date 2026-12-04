# How this bot handles your data

This bot is a self-hosted fork of [PluralKit](https://pluralkit.me). **It's run by a private person, not by the
PluralKit team,** so PluralKit's own privacy policy and terms of service don't apply to it. The person who runs it holds
your data and is the one to ask about it.

## What's stored

The bot stores data in a database on its host's machine:

- **What you give it:** your system, members and groups (names, descriptions, pronouns, avatars, proxy tags and so on),
  switch history, settings, and which Discord accounts are linked to your system.
- **Proxied message records:** for each message it proxies, a link to the proxied message, the ID of your original
  message, the ID of the Discord account that sent it and which member it was proxied as. This lets commands like
  `spp;message` and deleting by reaction work. A record is removed when the proxied message is deleted.

It **never stores the content of your messages** or their attachments. Attachments are passed straight through to the
proxied message.

Information on your profiles is **public by default**, as with PluralKit: anyone can look it up with commands unless you
make it private. See [PluralKit's privacy settings guide](https://pluralkit.me/guide/#privacy) (use `spp;` instead of
`pk;`).

## Short-lived data

- **Nicknames and avatars** of people who chatted in the last 5 minutes are kept in the bot's memory, to show reply
  previews without asking Discord. They're never written to disk and disappear on restart.
- **Recent-message details** (such as your last proxied message in each channel, for `spp;edit`) are kept for up to 30
  minutes.

## Logs

The bot is set up to log only problems, plus timing measurements when its host turns them on. It doesn't log message
content, member names, switches or Discord IDs in normal operation. If the host turns on more detailed logging to fix a
problem, those logs can include IDs and profile changes until the bot is restarted.

## Who sees your data

Only the bot and the person who runs it. The bot sends nothing anywhere except to Discord, plus fetching an import file
or image link when you give it one. There's no analytics or tracking.

## Getting or deleting your data

- `spp;export` gives you a copy of your system.
- `spp;system delete` deletes your system, members, groups and switches straight away. Proxied message records stay
  until those messages are deleted. Ask the person who runs the bot if you want them removed sooner.