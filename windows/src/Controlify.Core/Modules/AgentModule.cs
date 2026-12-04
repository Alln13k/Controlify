using System.Text.Json.Nodes;
using Controlify.Core.Sessions;

namespace Controlify.Core.Modules;

/// <summary>
/// A feature exposed to clients (system, audio, media…). A module declares methods and topics;
/// the core handles transport, authentication, subscriptions and capability negotiation.
/// Implement <see cref="IAsyncDisposable"/> to release resources on shutdown.
/// </summary>
public interface IAgentModule
{
    /// <summary>Module id, also the prefix of all its methods and topics (e.g. <c>system</c>).</summary>
    string Id { get; }

    int Version { get; }

    void Configure(IModuleBuilder builder);
}

public delegate ValueTask<JsonNode?> MethodHandler(MethodContext context, CancellationToken cancellationToken);

/// <summary>Produces one sample of a topic. Return <c>null</c> fields for unavailable values, never fake ones.</summary>
public delegate ValueTask<JsonNode?> TopicSampler(CancellationToken cancellationToken);

public sealed record TopicOptions(TimeSpan MinInterval, TimeSpan DefaultInterval, TimeSpan MaxInterval)
{
    public static TopicOptions Every(TimeSpan defaultInterval, TimeSpan? minInterval = null) =>
        new(minInterval ?? defaultInterval, defaultInterval, TimeSpan.FromSeconds(60));
}

public interface IModuleBuilder
{
    void Method(string name, MethodHandler handler);

    void Topic(string name, TopicOptions options, TopicSampler sampler);
}

public sealed class MethodContext(Session session, JsonObject parameters)
{
    public Session Session { get; } = session;

    public JsonObject Params { get; } = parameters;
}
