using System.Text.Json;
using System.Text.Json.Serialization;
using Controlify.Protocol;

namespace Controlify.Core.Hosting;

/// <summary>User-editable settings, persisted as <c>settings.json</c> in the data directory.</summary>
public sealed class AgentSettings
{
    public int Port { get; set; } = ProtocolConstants.DefaultPort;

    /// <summary>Display name shown on tablets. Defaults to the machine name.</summary>
    public string? DisplayName { get; set; }

    public bool ShowTrayIcon { get; set; } = true;

    /// <summary>Advertise the agent on the local network (mDNS) so tablets can find it again if its IP changes.</summary>
    public bool EnableDiscovery { get; set; } = true;
}

/// <summary>Where the agent keeps its state. One directory per user.</summary>
public sealed class AgentPaths
{
    public AgentPaths(string dataDirectory)
    {
        DataDirectory = dataDirectory;
        Directory.CreateDirectory(dataDirectory);
        Directory.CreateDirectory(LogsDirectory);
    }

    public string DataDirectory { get; }
    public string SettingsFile => Path.Combine(DataDirectory, "settings.json");
    public string IdentityFile => Path.Combine(DataDirectory, "agent.json");
    public string CertificateFile => Path.Combine(DataDirectory, "agent-certificate.bin");
    public string DevicesFile => Path.Combine(DataDirectory, "devices.json");
    public string LogsDirectory => Path.Combine(DataDirectory, "logs");

    public static string DefaultDataDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Controlify");
}

internal static class JsonFile
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static T? Read<T>(string path) where T : class
    {
        if (!File.Exists(path))
        {
            return null;
        }

        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize<T>(stream, Options);
    }

    /// <summary>Atomic write: temp file then rename, so a crash never leaves a half-written file.</summary>
    public static void Write<T>(string path, T value)
    {
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(value, Options));
        File.Move(tmp, path, overwrite: true);
    }
}

public static class AgentSettingsStore
{
    public static AgentSettings Load(AgentPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        AgentSettings? settings = null;
        try
        {
            settings = JsonFile.Read<AgentSettings>(paths.SettingsFile);
        }
        catch (JsonException)
        {
            // Corrupt settings fall back to defaults; the file is rewritten below.
        }

        if (settings is null)
        {
            settings = new AgentSettings();
            JsonFile.Write(paths.SettingsFile, settings);
        }

        return settings;
    }

    public static void Save(AgentPaths paths, AgentSettings settings)
    {
        ArgumentNullException.ThrowIfNull(paths);
        JsonFile.Write(paths.SettingsFile, settings);
    }
}
