using PluralKit.Core;

namespace PluralKit.Bot;

using Myriad.Builders;
using Myriad.Types;

public class System
{
    private readonly EmbedService _embeds;

    public System(EmbedService embeds, ModelRepository repo)
    {
        _embeds = embeds;
    }

    public async Task Query(Context ctx, PKSystem system)
    {
        if (system == null) throw Errors.NoSystemError(ctx.DefaultPrefix);
        if (ctx.MatchFlag("show-embed", "se"))
        {
            await ctx.Reply(text: EmbedService.LEGACY_EMBED_WARNING, embed: await _embeds.CreateSystemEmbed(ctx, system, ctx.LookupContextFor(system.Id)));
            return;
        }

        await ctx.Reply(components: await _embeds.CreateSystemMessageComponents(ctx, system, ctx.LookupContextFor(system.Id)));
    }

    public async Task New(Context ctx)
    {
        ctx.CheckNoSystem();

        var systemName = ctx.RemainderOrNull();
        if (systemName != null && systemName.Length > Limits.MaxSystemNameLength)
            throw Errors.StringTooLongError("System name", systemName.Length, Limits.MaxSystemNameLength);

        var system = await ctx.Repository.CreateSystem(systemName);
        await ctx.Repository.AddAccount(system.Id, ctx.Author.Id);

        var eb = new EmbedBuilder()
            .Title(
                $"{Emojis.Success} Your system has been created.")
            .Field(new Embed.Field("Getting Started",
                $"New to PK? Check out the Getting Started guide on setting up members and proxies (it uses `pk;`, this bot uses `{ctx.DefaultPrefix}`): https://pluralkit.me/start\n" +
                $"Otherwise, type `{ctx.DefaultPrefix}system` to view your system and `{ctx.DefaultPrefix}system help` for more information about commands you can use."))
            .Field(new Embed.Field($"{Emojis.Warn} Notice: Public By Default {Emojis.Warn}", "PluralKit is a bot meant to help you share information about your system. " +
                "Member descriptions are meant to be the equivalent to a Discord About Me. Because of this, any info you put in PK is **public by default**.\n" +
                "Note that this does **not** include message content, only member fields. For more information, check out " +
                $"[how this bot handles your data]({ForkInfo.PrivacyUrl}). "))
            .Field(new Embed.Field($"{Emojis.Warn} Notice: Not the official PluralKit {Emojis.Warn}",
                "This bot is a self-hosted fork of PluralKit, run by its host and not by the PluralKit team. " +
                $"PluralKit's Terms of Service don't cover it, and their support server can't help with it. For questions, {ForkInfo.SupportContact}."))
            .Field(new Embed.Field("System Recovery", "In the case of your Discord account getting lost or deleted, the person who runs this bot can help you recover your system. " +
                "In order to do so, they will need your **PluralKit token**. This is the *only* way you can prove ownership so they can help you recover your system. " +
                $"To get it, run `{ctx.DefaultPrefix}token` and then store it in a safe place.\n\n" +
                "Keep your token safe, if other people get access to it they can also use it to access your system. " +
                $"If your token is ever compromised run `{ctx.DefaultPrefix}token refresh` to invalidate the old token and get a new one."))
            .Field(new Embed.Field("Questions?", $"For questions, {ForkInfo.SupportContact}."));
        await ctx.Reply($"{Emojis.Warn} If you cannot see the rest of this message see [the FAQ](<https://pluralkit.me/faq/#why-do-most-of-pluralkit-s-messages-look-blank-or-empty>)", eb.Build());

    }

    public async Task DisplayId(Context ctx, PKSystem target)
    {
        if (target == null)
            throw Errors.NoSystemError(ctx.DefaultPrefix);

        await ctx.Reply(target.DisplayHid(ctx.Config));
    }
}