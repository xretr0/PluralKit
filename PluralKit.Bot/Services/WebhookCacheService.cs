using System.Collections.Concurrent;
using System.Text.Json;

using App.Metrics;

using Myriad.Cache;
using Myriad.Rest;
using Myriad.Rest.Types.Requests;
using Myriad.Types;

using PluralKit.Core;

using Serilog;

using StackExchange.Redis;

namespace PluralKit.Bot;

public class WebhookCacheService
{
    public static readonly string WebhookName = "PluralKit Proxy Webhook";

    // fork: how long a channel's webhook is kept in Redis. A webhook deleted sooner is caught by Discord's
    // "Unknown Webhook" error, which clears it here too.
    public static readonly TimeSpan StoredWebhookLifetime = TimeSpan.FromHours(24);
    private readonly IDiscordCache _cache;
    private readonly ILogger _logger;
    private readonly IMetrics _metrics;
    private readonly BotConfig _config;
    private readonly RedisService _redis;


    private readonly DiscordApiClient _rest;
    private readonly ConcurrentDictionary<ulong, Lazy<Task<Webhook>>> _webhooks;

    public WebhookCacheService(ILogger logger, IMetrics metrics, DiscordApiClient rest, IDiscordCache cache, BotConfig config,
                               RedisService redis)
    {
        _redis = redis;
        _metrics = metrics;
        _rest = rest;
        _cache = cache;
        _config = config;
        _logger = logger.ForContext<WebhookCacheService>();
        _webhooks = new ConcurrentDictionary<ulong, Lazy<Task<Webhook>>>();
    }

    public int CacheSize => _webhooks.Count;

    public async Task<Webhook> GetWebhook(ulong channelId)
    {
        // We cache the webhook through a Lazy<Task<T>>, this way we make sure to only create one webhook per channel
        // If the webhook is requested twice before it's actually been found, the Lazy<T> wrapper will stop the
        // webhook from being created twice.
        Lazy<Task<Webhook>> GetWebhookTaskInner()
        {
            Task<Webhook> Factory() => GetOrCreateWebhook(channelId);
            return _webhooks.GetOrAdd(channelId, new Lazy<Task<Webhook>>(Factory));
        }

        var lazyWebhookValue = GetWebhookTaskInner();

        // If we've cached a failed Task, we need to clear it and try again
        // This is so errors don't become "sticky" and *they* in turn get cached (not good)
        // although, keep in mind this block gets hit the call *after* the task failed (since we only await it below)
        if (lazyWebhookValue.IsValueCreated && lazyWebhookValue.Value.IsFaulted)
        {
            _logger.Warning(lazyWebhookValue.Value.Exception,
                "Cached webhook task for {Channel} faulted with below exception", channelId);

            // Specifically don't recurse here so we don't infinite-loop - if this one errors too, it'll "stick"
            // until next time this function gets hit (which is okay, probably).
            _webhooks.TryRemove(channelId, out _);
            lazyWebhookValue = GetWebhookTaskInner();
        }

        // It's possible to "move" a webhook to a different channel after creation
        // Here, we ensure it's actually still pointing towards the proper channel, and if not, wipe and refetch one.
        var webhook = await lazyWebhookValue.Value;
        if (webhook.ChannelId != channelId && webhook.ChannelId != 0)
            return await InvalidateAndRefreshWebhook(channelId, webhook);
        return webhook;
    }

    public async Task<Webhook> InvalidateAndRefreshWebhook(ulong channelId, Webhook webhook)
    {
        // note: webhook.ChannelId may not be the same as channelId >.>
        _logger.Debug("Refreshing webhook for channel {Channel}", webhook.ChannelId);

        _webhooks.TryRemove(webhook.ChannelId, out _);
        await TryForgetStoredWebhook(webhook.ChannelId);
        if (channelId != webhook.ChannelId)
            await TryForgetStoredWebhook(channelId);
        return await GetWebhook(channelId);
    }

    private async Task<Webhook?> GetOrCreateWebhook(ulong channelId)
    {
        _logger.Debug("Webhook for channel {Channel} not found in cache, trying to fetch", channelId);
        _metrics.Measure.Meter.Mark(BotMetrics.WebhookCacheMisses);

        var stored = await TryLoadStoredWebhook(channelId);
        if (stored != null)
            return stored;

        _logger.Debug("Finding webhook for channel {Channel}", channelId);
        var webhooks = await FetchChannelWebhooks(channelId);

        // If the channel has a webhook created by PK, just return that one
        var ourWebhook = webhooks.FirstOrDefault(hook => IsWebhookMine(hook));
        if (ourWebhook != null)
        {
            await TryStoreWebhook(channelId, ourWebhook);
            return ourWebhook;
        }

        // We don't have one, so we gotta create a new one
        // but first, make sure we haven't hit the webhook cap yet...
        if (webhooks.Length >= 15)
            throw new PKError(
                "This channel has the maximum amount of possible webhooks (15) already created. A server admin must delete one or more webhooks so PluralKit can create one for proxying.");

        var created = await DoCreateWebhook(channelId);
        await TryStoreWebhook(channelId, created);
        return created;
    }

    // fork: Redis only speeds up the first proxy in a channel after a restart, so any Redis trouble
    // falls back to asking Discord instead of failing the proxy.
    private async Task<Webhook?> TryLoadStoredWebhook(ulong channelId)
    {
        try
        {
            var data = await _redis.GetWebhook(channelId);
            return data == null ? null : StoredWebhook.Parse(data, channelId);
        }
        catch (Exception e) when (e is RedisException or TimeoutException)
        {
            _logger.Warning("Couldn't read a stored webhook from Redis ({Error}), fetching it from Discord", e.GetType().Name);
            return null;
        }
    }

    private async Task TryStoreWebhook(ulong channelId, Webhook webhook)
    {
        if (webhook.Token == null)
            return;
        try
        {
            await _redis.SetWebhook(channelId, StoredWebhook.Serialize(webhook), StoredWebhookLifetime);
        }
        catch (Exception e) when (e is RedisException or TimeoutException)
        {
            _logger.Warning("Couldn't store a webhook in Redis ({Error})", e.GetType().Name);
        }
    }

    private async Task TryForgetStoredWebhook(ulong channelId)
    {
        try
        {
            await _redis.DeleteWebhook(channelId);
        }
        catch (Exception e) when (e is RedisException or TimeoutException)
        {
            _logger.Warning("Couldn't remove a stored webhook from Redis ({Error})", e.GetType().Name);
        }
    }

    private async Task<Webhook[]> FetchChannelWebhooks(ulong channelId)
    {
        try
        {
            var webhooks = await _rest.GetChannelWebhooks(channelId);
            if (webhooks != null)
                return webhooks;

            // Getting a 404 / null response from the above generally means the channel type does
            // not support webhooks - this is detected elsewhere for proxying purposes, let's just
            // return an empty array here
            return new Webhook[0];
        }
        catch (HttpRequestException e)
        {
            _logger.Warning(e, "Error occurred while fetching webhook list");

            // This happens sometimes when Discord returns a malformed request for the webhook list
            // Nothing we can do than just assume that none exist.
            return new Webhook[0];
        }
    }

    private async Task<Webhook> DoCreateWebhook(ulong channelId)
    {
        _logger.Information("Creating new webhook for channel {Channel}", channelId);
        return await _rest.CreateWebhook(channelId, new CreateWebhookRequest(WebhookName));
    }

    private bool IsWebhookMine(Webhook arg) => arg.User?.Id == _config.ClientId && arg.Name == WebhookName;

    /// <summary>The parts of a webhook needed to proxy through it, as stored in Redis.</summary>
    public record StoredWebhook(ulong Id, string Token, ulong ChannelId)
    {
        public static string Serialize(Webhook webhook) =>
            JsonSerializer.Serialize(new StoredWebhook(webhook.Id, webhook.Token!, webhook.ChannelId));

        /// <summary>Returns null for anything unreadable or stored for another channel, so it gets fetched again.</summary>
        public static Webhook? Parse(string data, ulong channelId)
        {
            StoredWebhook? stored;
            try
            {
                stored = JsonSerializer.Deserialize<StoredWebhook>(data);
            }
            catch (JsonException)
            {
                return null;
            }

            if (stored == null || stored.Id == 0 || string.IsNullOrEmpty(stored.Token) || stored.ChannelId != channelId)
                return null;

            return new Webhook { Id = stored.Id, Token = stored.Token, ChannelId = stored.ChannelId, Name = WebhookName };
        }
    }
}