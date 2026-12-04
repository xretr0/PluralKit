#nullable enable
using Microsoft.Extensions.Caching.Memory;

using Myriad.Types;

using PluralKit.Bot;

using Xunit;

namespace PluralKit.Tests;

public class ForkCacheTests
{
    public class ReplyAuthors
    {
        private readonly ReplyAuthorCache _cache = new(new MemoryCache(new MemoryCacheOptions()));
        private int _fetches;

        private Task<ReplyAuthorCache.AuthorInfo> Fetch(string nickname)
        {
            _fetches++;
            return Task.FromResult(new ReplyAuthorCache.AuthorInfo(nickname, null));
        }

        [Fact]
        public async Task RememberedAuthorNeedsNoFetch()
        {
            _cache.Remember(1, 2, new ReplyAuthorCache.AuthorInfo("Nick", "avatarhash"));

            var info = await _cache.GetOrFetch(1, 2, () => Fetch("Fetched"));

            Assert.Equal(new ReplyAuthorCache.AuthorInfo("Nick", "avatarhash"), info);
            Assert.Equal(0, _fetches);
        }

        [Fact]
        public async Task UnknownAuthorIsFetchedOnceThenCached()
        {
            var first = await _cache.GetOrFetch(1, 2, () => Fetch("Fetched"));
            var second = await _cache.GetOrFetch(1, 2, () => Fetch("Again"));

            Assert.Equal("Fetched", first.Nickname);
            Assert.Equal("Fetched", second.Nickname);
            Assert.Equal(1, _fetches);
        }

        [Fact]
        public async Task EmptyResultIsCachedToo()
        {
            await _cache.GetOrFetch(1, 2, () => { _fetches++; return Task.FromResult(new ReplyAuthorCache.AuthorInfo(null, null)); });
            await _cache.GetOrFetch(1, 2, () => Fetch("Again"));

            Assert.Equal(1, _fetches);
        }

        [Fact]
        public async Task NicknamesArePerServer()
        {
            _cache.Remember(1, 2, new ReplyAuthorCache.AuthorInfo("In server 1", null));

            var other = await _cache.GetOrFetch(9, 2, () => Fetch("In server 9"));

            Assert.Equal("In server 9", other.Nickname);
            Assert.Equal(1, _fetches);
        }

        [Fact]
        public async Task NewerMessageUpdatesTheNickname()
        {
            _cache.Remember(1, 2, new ReplyAuthorCache.AuthorInfo("Old", null));
            _cache.Remember(1, 2, new ReplyAuthorCache.AuthorInfo("New", null));

            var info = await _cache.GetOrFetch(1, 2, () => Fetch("Fetched"));

            Assert.Equal("New", info.Nickname);
        }
    }

    public class StoredWebhooks
    {
        private static readonly Webhook Hook = new() { Id = 10, Token = "secret-token", ChannelId = 20, GuildId = 30 };

        [Fact]
        public void RoundTripsWhatProxyingNeeds()
        {
            var parsed = WebhookCacheService.StoredWebhook.Parse(WebhookCacheService.StoredWebhook.Serialize(Hook), 20);

            Assert.NotNull(parsed);
            Assert.Equal(10ul, parsed!.Id);
            Assert.Equal("secret-token", parsed.Token);
            Assert.Equal(20ul, parsed.ChannelId);
            Assert.Equal(WebhookCacheService.WebhookName, parsed.Name);
        }

        [Fact]
        public void IgnoresWebhookStoredForAnotherChannel() =>
            Assert.Null(WebhookCacheService.StoredWebhook.Parse(WebhookCacheService.StoredWebhook.Serialize(Hook), 99));

        [Theory]
        [InlineData("not json")]
        [InlineData("null")]
        [InlineData("{}")]
        [InlineData("{\"Id\":10,\"Token\":\"\",\"ChannelId\":20}")]
        [InlineData("{\"Id\":0,\"Token\":\"t\",\"ChannelId\":20}")]
        public void IgnoresUnreadableData(string data) =>
            Assert.Null(WebhookCacheService.StoredWebhook.Parse(data, 20));
    }
}