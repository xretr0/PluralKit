using NodaTime;

using Serilog;

namespace PluralKit.Bot;

/// <summary>
/// Records when each stage of one proxy finished, measured from when Discord created the trigger message.
/// Only durations are logged: never message content, IDs or anything else about the user.
/// "Received" includes Discord's delivery time and any clock difference between Discord and this host.
/// Logged at Warning level so it still shows when the log level is kept at Warning to keep private data out of logs:
/// it's only produced when LogProxyTiming is turned on.
/// </summary>
public class ProxyTiming
{
    private readonly IClock _clock;
    private readonly Instant _triggerCreated;

    public ProxyTiming(IClock clock, ulong triggerMessageId)
    {
        _clock = clock;
        _triggerCreated = DiscordUtils.SnowflakeToInstant(triggerMessageId);
        Received = Elapsed();
    }

    public Duration Received { get; }
    public Duration? Proxied { get; private set; }
    public Duration? TriggerDeleted { get; private set; }

    private Duration Elapsed() => _clock.GetCurrentInstant() - _triggerCreated;

    public void MarkProxied() => Proxied = Elapsed();

    public void MarkTriggerDeleted() => TriggerDeleted = Elapsed();

    public void Log(ILogger logger) =>
        logger.Warning(
            "Proxy timing, ms after the trigger was sent: received {ReceivedMs}, proxied {ProxiedMs}, trigger deleted {TriggerDeletedMs} (bot processing {ProcessingMs})",
            ToMs(Received), ToMs(Proxied), ToMs(TriggerDeleted), ToMs(Proxied - Received));

    private static long? ToMs(Duration? duration) => (long?)duration?.TotalMilliseconds;
}