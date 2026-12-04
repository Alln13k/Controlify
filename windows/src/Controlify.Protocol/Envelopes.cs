using System.Text.Json;
using System.Text.Json.Nodes;

namespace Controlify.Protocol;

public sealed record AgentInfo(string Id, string Name, string Version, string Os)
{
    public JsonObject ToJson() => new()
    {
        ["id"] = Id,
        ["name"] = Name,
        ["version"] = Version,
        ["os"] = Os,
    };
}

/// <summary>A parsed <c>req</c> envelope.</summary>
public sealed record Request(string Id, string Method, JsonObject Params)
{
    public static bool TryParse(string json, out Request? request, out string? error)
    {
        request = null;
        error = null;
        JsonNode? node;
        try
        {
            node = JsonNode.Parse(json);
        }
        catch (JsonException)
        {
            error = "Malformed JSON.";
            return false;
        }

        if (node is not JsonObject obj || obj["t"]?.GetValueKind() != JsonValueKind.String || (string?)obj["t"] != "req")
        {
            error = "Expected a 'req' envelope.";
            return false;
        }

        var id = obj["id"]?.GetValueKind() == JsonValueKind.String ? (string?)obj["id"] : null;
        var method = obj["m"]?.GetValueKind() == JsonValueKind.String ? (string?)obj["m"] : null;
        if (string.IsNullOrEmpty(id) || id.Length > 64 || string.IsNullOrEmpty(method))
        {
            error = "Missing 'id' or 'm'.";
            return false;
        }

        var p = obj["p"] as JsonObject ?? new JsonObject();
        p.Parent?.AsObject().Remove("p");
        request = new Request(id, method, p);
        return true;
    }
}

/// <summary>Builders for agent → client envelopes.</summary>
public static class Envelope
{
    public static JsonObject Hello(AgentInfo agent, string nonce) => new()
    {
        ["t"] = "hello",
        ["v"] = ProtocolConstants.Version,
        ["agent"] = agent.ToJson(),
        ["nonce"] = nonce,
    };

    public static JsonObject Result(string id, JsonNode? result) => new()
    {
        ["t"] = "res",
        ["id"] = id,
        ["ok"] = true,
        ["r"] = result ?? new JsonObject(),
    };

    public static JsonObject Error(string id, string code, string message) => new()
    {
        ["t"] = "res",
        ["id"] = id,
        ["ok"] = false,
        ["e"] = new JsonObject { ["code"] = code, ["msg"] = message },
    };

    public static JsonObject Event(string topic, long seq, JsonNode? data) => new()
    {
        ["t"] = "evt",
        ["topic"] = topic,
        ["seq"] = seq,
        ["d"] = data,
    };
}

/// <summary>Typed accessors for request parameters; throw <see cref="ProtocolException"/> on bad input.</summary>
public static class Params
{
    public static string RequireString(this JsonObject p, string name, int maxLength = 4096)
    {
        if (p[name] is JsonValue v && v.GetValueKind() == JsonValueKind.String)
        {
            var s = v.GetValue<string>();
            if (s.Length > 0 && s.Length <= maxLength)
            {
                return s;
            }
        }

        throw new ProtocolException(ErrorCodes.BadRequest, $"Parameter '{name}' must be a non-empty string.");
    }

    public static string? OptionalString(this JsonObject p, string name, int maxLength = 4096) =>
        p[name] is null ? null : p.RequireString(name, maxLength);

    public static int? OptionalInt(this JsonObject p, string name)
    {
        if (p[name] is null)
        {
            return null;
        }

        if (p[name] is JsonValue v && v.GetValueKind() == JsonValueKind.Number && v.TryGetValue(out int i))
        {
            return i;
        }

        if (p[name] is JsonValue d && d.GetValueKind() == JsonValueKind.Number && d.TryGetValue(out double dbl) && dbl is >= int.MinValue and <= int.MaxValue)
        {
            return (int)dbl;
        }

        throw new ProtocolException(ErrorCodes.BadRequest, $"Parameter '{name}' must be an integer.");
    }
}
