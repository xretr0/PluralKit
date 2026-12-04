#nullable enable
using Myriad.Extensions;
using Myriad.Types;

using NodaTime;

using PluralKit.Bot;

using Xunit;

namespace PluralKit.Tests;

public class ProxyLatencyTests
{
    public class DeleteDelayConfig
    {
        [Fact]
        public void DefaultsToUpstreamOneSecond() =>
            Assert.Equal(TimeSpan.FromSeconds(1), new BotConfig().ProxyDeleteDelay);

        [Theory]
        [InlineData(0)]
        [InlineData(250)]
        public void AcceptsZeroOrMore(int delayMs)
        {
            var config = new BotConfig { ProxyDeleteDelayMs = delayMs };
            config.Validate();
            Assert.Equal(TimeSpan.FromMilliseconds(delayMs), config.ProxyDeleteDelay);
        }

        [Fact]
        public void RejectsNegative() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new BotConfig { ProxyDeleteDelayMs = -1 }.Validate());
    }

    public class Timing
    {
        private class SteppingClock: IClock
        {
            public Instant Now { get; set; }
            public Instant GetCurrentInstant() => Now;
        }

        // A snowflake whose timestamp is exactly `ms` after the Discord epoch.
        private static ulong SnowflakeAt(long ms) => (ulong)ms << 22;

        private static readonly Instant DiscordEpoch = Instant.FromUtc(2015, 1, 1, 0, 0, 0);

        [Fact]
        public void MeasuresEachStageFromWhenTheTriggerWasSent()
        {
            const long sentMs = 1_000_000;
            var clock = new SteppingClock { Now = DiscordEpoch + Duration.FromMilliseconds(sentMs + 40) };

            var timing = new ProxyTiming(clock, SnowflakeAt(sentMs));
            clock.Now += Duration.FromMilliseconds(200);
            timing.MarkProxied();
            clock.Now += Duration.FromMilliseconds(250);
            timing.MarkTriggerDeleted();

            Assert.Equal(Duration.FromMilliseconds(40), timing.Received);
            Assert.Equal(Duration.FromMilliseconds(240), timing.Proxied);
            Assert.Equal(Duration.FromMilliseconds(490), timing.TriggerDeleted);
        }

        [Fact]
        public void UnfinishedStagesStayEmpty()
        {
            var clock = new SteppingClock { Now = DiscordEpoch + Duration.FromMilliseconds(10) };
            var timing = new ProxyTiming(clock, SnowflakeAt(0));

            Assert.Null(timing.Proxied);
            Assert.Null(timing.TriggerDeleted);
        }
    }

    // Proxying now reads the sender's roles from the message event instead of fetching the member from Discord.
    // These check that the partial member in the event is all the permission check needs.
    public class SenderPermissionsFromEventMember
    {
        private const ulong GuildId = 100;
        private const ulong TtsRoleId = 200;
        private const ulong UserId = 300;

        private static readonly Guild Guild = new()
        {
            Id = GuildId,
            OwnerId = 1,
            Roles = new[]
            {
                new Role { Id = GuildId, Permissions = PermissionSet.ViewChannel | PermissionSet.SendMessages },
                new Role { Id = TtsRoleId, Permissions = PermissionSet.SendTtsMessages },
            },
        };

        private static Channel TextChannel(params Channel.Overwrite[] overwrites) => new()
        {
            Id = 400,
            GuildId = GuildId,
            Type = Channel.ChannelType.GuildText,
            PermissionOverwrites = overwrites,
        };

        private static PermissionSet For(Channel channel, params ulong[] roles) =>
            PermissionExtensions.PermissionsFor(Guild, channel, UserId, new GuildMemberPartial { Roles = roles });

        [Fact]
        public void RoleFromEventGrantsTts() =>
            Assert.True(For(TextChannel(), TtsRoleId).HasFlag(PermissionSet.SendTtsMessages));

        [Fact]
        public void NoTtsRoleMeansNoTts() =>
            Assert.False(For(TextChannel()).HasFlag(PermissionSet.SendTtsMessages));

        [Fact]
        public void ChannelOverwriteOnEventRoleDeniesTts()
        {
            var channel = TextChannel(new Channel.Overwrite
            {
                Id = TtsRoleId,
                Type = Channel.OverwriteType.Role,
                Deny = PermissionSet.SendTtsMessages,
            });
            Assert.False(For(channel, TtsRoleId).HasFlag(PermissionSet.SendTtsMessages));
        }
    }
}