#nullable enable
using PluralKit.Bot;

using Xunit;

namespace PluralKit.Tests;

// ForkInfo is static, so these run one at a time and reset it afterwards.
[Collection(nameof(ForkInfoTests))]
public class ForkInfoTests: IDisposable
{
    public void Dispose() => ForkInfo.Configure(new BotConfig());

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void FallsBackToAskingTheHost(string? contact)
    {
        ForkInfo.Configure(new BotConfig { SupportContact = contact });
        Assert.Equal("ask the person who runs this bot", ForkInfo.SupportContact);
    }

    [Fact]
    public void UsesConfiguredContactTrimmed()
    {
        ForkInfo.Configure(new BotConfig { SupportContact = "  message @someone on Discord " });
        Assert.Equal("message @someone on Discord", ForkInfo.SupportContact);
        Assert.Contains("For help, message @someone on Discord.", ForkInfo.NotOfficialNotice);
    }

    [Fact]
    public void LinksPointToTheFork()
    {
        Assert.StartsWith(ForkInfo.SourceUrl, ForkInfo.PrivacyUrl);
        Assert.Equal(ForkInfo.SourceUrl + "/commit/abc123", ForkInfo.CommitUrl("abc123"));
        Assert.DoesNotContain("PluralKit/PluralKit", ForkInfo.SourceUrl);
    }
}