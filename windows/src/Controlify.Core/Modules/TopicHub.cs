using System.Collections.Concurrent;
using Controlify.Core.Sessions;
using Controlify.Protocol;
using Microsoft.Extensions.Logging;

namespace Controlify.Core.Modules;

/// <summary>
/// Fans topic samples out to subscribed sessions. A topic is sampled only while at least one
/// session is subscribed, at the fastest requested interval; each session receives samples at its own pace.
/// </summary>
public sealed class TopicHub : IAsyncDisposable
{
    private readonly ModuleRegistry _registry;
    private readonly ILogger _logger;
    private readonly TimeProvider _time;
    private readonly ConcurrentDictionary<string, TopicRunner> _runners = new(StringComparer.Ordinal);

    public TopicHub(ModuleRegistry registry, ILogger<TopicHub> logger, TimeProvider time)
    {
        _registry = registry;
        _logger = logger;
        _time = time;
    }

    /// <returns>The effective interval in milliseconds.</returns>
    public int Subscribe(Session session, string topic, int? intervalMs)
    {
        ArgumentNullException.ThrowIfNull(session);
        var definition = _registry.FindTopic(topic) ?? throw new ProtocolException(ErrorCodes.UnknownTopic, $"Unknown topic '{topic}'.");
        var o = definition.Options;
        var requested = intervalMs is { } ms ? TimeSpan.FromMilliseconds(ms) : o.DefaultInterval;
        var interval = requested < o.MinInterval ? o.MinInterval : requested > o.MaxInterval ? o.MaxInterval : requested;
        _runners.GetOrAdd(topic, _ => new TopicRunner(definition, _logger, _time)).Add(session, interval);
        return (int)interval.TotalMilliseconds;
    }

    public void Unsubscribe(Session session, string topic)
    {
        if (_runners.TryGetValue(topic, out var runner))
        {
            runner.Remove(session);
        }
    }

    public void RemoveSession(Session session)
    {
        foreach (var runner in _runners.Values)
        {
            runner.Remove(session);
        }
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var runner in _runners.Values)
        {
            await runner.StopAsync().ConfigureAwait(false);
        }
    }

#pragma warning disable CA1001 // The CTS is disposed in StopLocked whenever sampling stops.
    private sealed class TopicRunner(TopicDefinition definition, ILogger logger, TimeProvider time)
#pragma warning restore CA1001
    {
        private readonly Lock _gate = new();
        private readonly Dictionary<Session, Subscriber> _subscribers = [];
        private CancellationTokenSource? _cts;
        private Task? _loop;
        private long _seq;

        public void Add(Session session, TimeSpan interval)
        {
            lock (_gate)
            {
                _subscribers[session] = new Subscriber(interval);
                if (_loop is null)
                {
                    _cts = new CancellationTokenSource();
                    _loop = Task.Run(() => RunAsync(_cts.Token));
                }
            }
        }

        public void Remove(Session session)
        {
            lock (_gate)
            {
                if (_subscribers.Remove(session) && _subscribers.Count == 0)
                {
                    StopLocked();
                }
            }
        }

        public async Task StopAsync()
        {
            Task? loop;
            lock (_gate)
            {
                loop = _loop;
                StopLocked();
            }

            if (loop is not null)
            {
                try
                {
                    await loop.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                }
            }
        }

        private void StopLocked()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            _loop = null;
        }

        private async Task RunAsync(CancellationToken ct)
        {
            logger.LogDebug("Sampling topic {Topic} started.", definition.Name);
            while (!ct.IsCancellationRequested)
            {
                KeyValuePair<Session, Subscriber>[] targets;
                TimeSpan tick;
                lock (_gate)
                {
                    targets = _subscribers.ToArray();
                    tick = targets.Length == 0 ? definition.Options.DefaultInterval : targets.Min(t => t.Value.Interval);
                }

                var now = time.GetTimestamp();
                var due = targets.Where(t => t.Value.IsDue(time, now)).ToArray();
                if (due.Length > 0)
                {
                    try
                    {
                        var sample = await definition.Sampler(ct).ConfigureAwait(false);
                        var seq = Interlocked.Increment(ref _seq);
                        foreach (var (session, subscriber) in due)
                        {
                            session.TrySendEvent(Envelope.Event(definition.Name, seq, sample?.DeepClone()));
                            subscriber.LastSent = now;
                        }
                    }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested)
                    {
                        break;
                    }
#pragma warning disable CA1031 // A failing sampler must not kill the loop.
                    catch (Exception ex)
#pragma warning restore CA1031
                    {
                        logger.LogWarning(ex, "Sampling topic {Topic} failed.", definition.Name);
                    }
                }

                try
                {
                    await Task.Delay(tick, time, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }

            logger.LogDebug("Sampling topic {Topic} stopped.", definition.Name);
        }
    }

    private sealed class Subscriber(TimeSpan interval)
    {
        public TimeSpan Interval { get; } = interval;

        public long? LastSent { get; set; }

        // 10 % tolerance so timer jitter does not skip every other sample.
        public bool IsDue(TimeProvider time, long now) =>
            LastSent is not { } last || time.GetElapsedTime(last, now) >= Interval * 0.9;
    }
}
