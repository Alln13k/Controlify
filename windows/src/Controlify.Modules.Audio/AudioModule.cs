using System.Text.Json.Nodes;
using Controlify.Core.Modules;
using Controlify.Protocol;

namespace Controlify.Modules.Audio;

public interface IAudioController
{
    JsonObject Snapshot();
    void Apply(string target, string? sessionId, double? volume, bool? mute);
}

public sealed class AudioModule(IAudioController controller) : IAgentModule
{
    public string Id => "audio";
    public int Version => 1;

    public void Configure(IModuleBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Method("audio.state", (_, _) => ValueTask.FromResult<JsonNode?>(controller.Snapshot()));
        builder.Method("audio.set", (context, _) =>
        {
            var p = context.Params;
            var target = p.RequireString("target", 16);
            if (target is not ("master" or "microphone" or "session"))
                throw new ProtocolException(ErrorCodes.BadRequest, "Unknown audio target.");
            double? volume = null;
            bool? mute = null;
            if (p.ContainsKey("volume"))
            {
                if (p["volume"] is not JsonValue v || !v.TryGetValue<double>(out var n) || !double.IsFinite(n) || n is < 0 or > 1)
                    throw new ProtocolException(ErrorCodes.BadRequest, "volume must be between 0 and 1.");
                volume = n;
            }
            if (p.ContainsKey("mute"))
            {
                if (p["mute"] is not JsonValue v || !v.TryGetValue<bool>(out var b))
                    throw new ProtocolException(ErrorCodes.BadRequest, "mute must be a boolean.");
                mute = b;
            }
            if (volume is null && mute is null) throw new ProtocolException(ErrorCodes.BadRequest, "Specify volume or mute.");
            controller.Apply(target, target == "session" ? p.RequireString("sessionId", 2048) : null, volume, mute);
            return ValueTask.FromResult<JsonNode?>(controller.Snapshot());
        });
        builder.Topic("audio.state", TopicOptions.Every(TimeSpan.FromSeconds(1)), _ => ValueTask.FromResult<JsonNode?>(controller.Snapshot()));
    }
}
