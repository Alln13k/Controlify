using System.Text.Json.Nodes;
using Controlify.Protocol;

namespace Controlify.Core.Modules;

public sealed record TopicDefinition(string Name, string ModuleId, TopicOptions Options, TopicSampler Sampler);

/// <summary>Collects module methods and topics and describes them as <c>Capabilities</c>.</summary>
public sealed class ModuleRegistry
{
    public const string CoreModuleId = "agent";

    private readonly Dictionary<string, MethodHandler> _methods = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TopicDefinition> _topics = new(StringComparer.Ordinal);
    private readonly List<(IAgentModule Module, List<string> Methods, List<string> Topics)> _descriptors = [];

    public ModuleRegistry(IEnumerable<IAgentModule> modules)
    {
        ArgumentNullException.ThrowIfNull(modules);
        foreach (var module in modules)
        {
            if (module.Id == CoreModuleId || _descriptors.Any(d => d.Module.Id == module.Id))
            {
                throw new InvalidOperationException($"Duplicate or reserved module id '{module.Id}'.");
            }

            var builder = new Builder(this, module.Id);
            module.Configure(builder);
            _descriptors.Add((module, builder.Methods, builder.Topics));
        }
    }

    public IEnumerable<IAgentModule> Modules => _descriptors.Select(d => d.Module);

    public MethodHandler? FindMethod(string name) => _methods.GetValueOrDefault(name);

    public TopicDefinition? FindTopic(string name) => _topics.GetValueOrDefault(name);

    public JsonObject DescribeCapabilities()
    {
        var modules = new JsonArray
        {
            Describe(CoreModuleId, 1, [Methods.Ping, Methods.Capabilities, Methods.Subscribe, Methods.Unsubscribe], []),
        };
        foreach (var (module, methods, topics) in _descriptors)
        {
            modules.Add(Describe(module.Id, module.Version, methods, topics));
        }

        return new JsonObject { ["modules"] = modules };
    }

    private static JsonObject Describe(string id, int version, IEnumerable<string> methods, IEnumerable<string> topics) => new()
    {
        ["id"] = id,
        ["version"] = version,
        ["methods"] = new JsonArray(methods.Select(m => (JsonNode)m).ToArray()),
        ["topics"] = new JsonArray(topics.Select(t => (JsonNode)t).ToArray()),
    };

    private sealed class Builder(ModuleRegistry registry, string moduleId) : IModuleBuilder
    {
        public List<string> Methods { get; } = [];

        public List<string> Topics { get; } = [];

        public void Method(string name, MethodHandler handler)
        {
            EnsureNamespaced(name);
            if (!registry._methods.TryAdd(name, handler))
            {
                throw new InvalidOperationException($"Method '{name}' is already registered.");
            }

            Methods.Add(name);
        }

        public void Topic(string name, TopicOptions options, TopicSampler sampler)
        {
            EnsureNamespaced(name);
            if (!registry._topics.TryAdd(name, new TopicDefinition(name, moduleId, options, sampler)))
            {
                throw new InvalidOperationException($"Topic '{name}' is already registered.");
            }

            Topics.Add(name);
        }

        private void EnsureNamespaced(string name)
        {
            if (!name.StartsWith(moduleId + ".", StringComparison.Ordinal) || name.Length <= moduleId.Length + 1)
            {
                throw new InvalidOperationException($"'{name}' must be prefixed with '{moduleId}.'.");
            }
        }
    }
}
