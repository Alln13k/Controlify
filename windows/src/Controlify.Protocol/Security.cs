using System.Globalization;
using System.Text;

namespace Controlify.Protocol;

/// <summary>Exact strings signed by devices. Must match the Android implementation byte for byte.</summary>
public static class SignedPayloads
{
    public static string Auth(string nonce, string agentId, string deviceId, string fingerprint) =>
        string.Join('\n', "controlify-auth-v1", nonce, agentId, deviceId, fingerprint);

    public static string Pair(string nonce, string agentId, string deviceId, string fingerprint, string secret) =>
        string.Join('\n', "controlify-pair-v1", nonce, agentId, deviceId, fingerprint, secret);
}

public static class Base64Url
{
    public static string Encode(ReadOnlySpan<byte> data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static byte[] Decode(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var s = value.Replace('-', '+').Replace('_', '/');
        s = (s.Length % 4) switch { 2 => s + "==", 3 => s + "=", _ => s };
        return Convert.FromBase64String(s);
    }

    public static bool TryDecode(string value, out byte[] bytes)
    {
        try
        {
            bytes = Decode(value);
            return true;
        }
        catch (FormatException)
        {
            bytes = [];
            return false;
        }
    }
}

public static class Fingerprints
{
    /// <summary>Human-comparable form: first 6 bytes, uppercase, e.g. <c>9F86-D081-884C</c>.</summary>
    public static string ShortForm(string fingerprintHex)
    {
        ArgumentNullException.ThrowIfNull(fingerprintHex);
        if (fingerprintHex.Length < 12)
        {
            throw new ArgumentException("Fingerprint too short.", nameof(fingerprintHex));
        }

        var head = fingerprintHex[..12].ToUpperInvariant();
        var sb = new StringBuilder();
        for (var i = 0; i < 12; i += 4)
        {
            if (i > 0)
            {
                sb.Append('-');
            }

            sb.Append(head, i, 4);
        }

        return sb.ToString();
    }

    public static bool IsValid(string? fingerprintHex) =>
        fingerprintHex is { Length: 64 } && fingerprintHex.All(c => char.IsAsciiHexDigitLower(c) || char.IsAsciiDigit(c));
}

/// <summary><c>controlify://pair?...</c> — the QR code payload.</summary>
public sealed record PairingUri(string AgentId, string Name, IReadOnlyList<string> Hosts, int Port, string Fingerprint, string Token)
{
    public override string ToString()
    {
        var hosts = string.Join(',', Hosts);
        return string.Create(CultureInfo.InvariantCulture,
            $"{ProtocolConstants.UriScheme}://pair?v={ProtocolConstants.Version}&id={Uri.EscapeDataString(AgentId)}&n={Uri.EscapeDataString(Name)}&h={Uri.EscapeDataString(hosts).Replace("%2C", ",", StringComparison.Ordinal)}&p={Port}&fp={Fingerprint}&t={Token}");
    }

    public static bool TryParse(string value, out PairingUri? result)
    {
        result = null;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme != ProtocolConstants.UriScheme || uri.Host != "pair")
        {
            return false;
        }

        var q = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=', 2);
            q[kv[0]] = kv.Length == 2 ? Uri.UnescapeDataString(kv[1]) : string.Empty;
        }

        if (!q.TryGetValue("v", out var v) || v != "1"
            || !q.TryGetValue("id", out var id) || id.Length == 0
            || !q.TryGetValue("h", out var h)
            || !q.TryGetValue("p", out var p) || !int.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out var port) || port is < 1 or > 65535
            || !q.TryGetValue("fp", out var fp) || !Fingerprints.IsValid(fp)
            || !q.TryGetValue("t", out var t) || t.Length == 0)
        {
            return false;
        }

        var hosts = h.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (hosts.Length == 0)
        {
            return false;
        }

        result = new PairingUri(id, q.GetValueOrDefault("n", id), hosts, port, fp, t);
        return true;
    }
}
