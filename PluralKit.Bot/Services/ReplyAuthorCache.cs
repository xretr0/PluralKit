using Microsoft.Extensions.Caching.Memory;

namespace PluralKit.Bot;

/// <summary>
/// Remembers server nicknames and avatars briefly, for the author line of reply embeds.
/// Every message event already carries its sender's nickname and avatar, so replies to anyone who spoke recently need no
/// Discord request; anyone else is fetched once and remembered. Kept in memory only, never logged or stored.
/// </summary>
public class ReplyAuthorCache
{
    public static readonly TimeSpan DefaultLifetime = TimeSpan.FromMinutes(5);

    private readonly IMemoryCache _cache;
    private readonly TimeSpan _lifetime;

    public ReplyAuthorCache(IMemoryCache cache) : this(cache, DefaultLifetime) { }

    public ReplyAuthorCache(IMemoryCache cache, TimeSpan lifetime)
    {
        _cache = cache;
        _lifetime = lifetime;
    }

    public record AuthorInfo(string? Nickname, string? Avatar);

    private record Key(ulong GuildId, ulong UserId);

    public void Remember(ulong guildId, ulong userId, AuthorInfo info) =>
        _cache.Set(new Key(guildId, userId), info, _lifetime);

    public async Task<AuthorInfo> GetOrFetch(ulong guildId, ulong userId, Func<Task<AuthorInfo>> fetch)
    {
        var key = new Key(guildId, userId);
        if (_cache.TryGetValue(key, out AuthorInfo? cached) && cached != null)
            return cached;

        var info = await fetch();
        _cache.Set(key, info, _lifetime);
        return info;
    }
}