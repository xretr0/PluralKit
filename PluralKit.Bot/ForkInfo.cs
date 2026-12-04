namespace PluralKit.Bot;

/// <summary>
/// Where this self-hosted fork points people instead of the official PluralKit team, who don't run it.
/// </summary>
public static class ForkInfo
{
    public const string SourceUrl = "https://github.com/xretr0/PluralKit";
    public const string PrivacyUrl = SourceUrl + "/blob/main/fork-docs/privacy.md";
    public const string GuideUrl = SourceUrl + "/blob/main/fork-docs/getting-started.md";

    // Completes sentences like "For help, ..." and "or ... to raise your limit".
    public const string DefaultSupportContact = "ask the person who runs this bot";

    public static string SupportContact { get; private set; } = DefaultSupportContact;

    public static void Configure(BotConfig config) =>
        SupportContact = string.IsNullOrWhiteSpace(config.SupportContact)
            ? DefaultSupportContact
            : config.SupportContact.Trim();

    public static string CommitUrl(string commit) => $"{SourceUrl}/commit/{commit}";

    public static string NotOfficialNotice =>
        $"This bot is a self-hosted fork of PluralKit ([source]({SourceUrl})). It isn't run by the PluralKit team, so please don't ask them for help with it. For help, {SupportContact}.";
}