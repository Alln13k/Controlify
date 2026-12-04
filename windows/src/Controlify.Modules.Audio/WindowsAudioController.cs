using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using Controlify.Protocol;
using NAudio.CoreAudioApi;

namespace Controlify.Modules.Audio;

/// <summary>Short-lived Core Audio handles, serialized across polling and commands.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsAudioController : IAudioController
{
    private readonly Lock _gate = new();

    public JsonObject Snapshot()
    {
        lock (_gate)
        {
            using var enumerator = new MMDeviceEnumerator();
            var sessions = new JsonArray();
            JsonObject? output = ReadEndpoint(enumerator, DataFlow.Render, sessions);
            JsonObject? input = ReadEndpoint(enumerator, DataFlow.Capture, null);
            return new JsonObject { ["master"] = output, ["microphone"] = input, ["sessions"] = sessions };
        }
    }

    private static JsonObject? ReadEndpoint(MMDeviceEnumerator enumerator, DataFlow flow, JsonArray? sessions)
    {
        try
        {
            using var device = enumerator.GetDefaultAudioEndpoint(flow, Role.Multimedia);
            var endpoint = new JsonObject { ["name"] = device.FriendlyName, ["volume"] = (double)device.AudioEndpointVolume.MasterVolumeLevelScalar, ["mute"] = device.AudioEndpointVolume.Mute };
            if (sessions is not null)
            {
                var collection = device.AudioSessionManager.Sessions;
                for (var i = 0; i < collection.Count; i++)
                {
                    using var session = collection[i];
                    try
                    {
                        if (session.State == NAudio.CoreAudioApi.Interfaces.AudioSessionState.AudioSessionStateExpired) continue;
                        var name = session.DisplayName;
                        if (string.IsNullOrWhiteSpace(name))
                        {
                            try { using var process = Process.GetProcessById((int)session.GetProcessID); name = process.ProcessName; }
                            catch (ArgumentException) { name = "Application"; }
                        }
                        sessions.Add(new JsonObject { ["id"] = session.GetSessionInstanceIdentifier, ["name"] = session.IsSystemSoundsSession ? "Sons système" : name, ["volume"] = (double)session.SimpleAudioVolume.Volume, ["mute"] = session.SimpleAudioVolume.Mute });
                    }
                    catch (COMException) { /* Session disappeared during enumeration. */ }
                }
            }
            return endpoint;
        }
        catch (COMException) { return null; }
    }

    public void Apply(string target, string? sessionId, double? volume, bool? mute)
    {
        lock (_gate)
        {
            try
            {
                using var enumerator = new MMDeviceEnumerator();
                using var device = enumerator.GetDefaultAudioEndpoint(target == "microphone" ? DataFlow.Capture : DataFlow.Render, Role.Multimedia);
                if (target != "session")
                {
                    if (volume is { } v) device.AudioEndpointVolume.MasterVolumeLevelScalar = (float)v;
                    if (mute is { } m) device.AudioEndpointVolume.Mute = m;
                    return;
                }
                var sessions = device.AudioSessionManager.Sessions;
                for (var i = 0; i < sessions.Count; i++)
                {
                    using var session = sessions[i];
                    if (session.GetSessionInstanceIdentifier != sessionId) continue;
                    if (volume is { } v) session.SimpleAudioVolume.Volume = (float)v;
                    if (mute is { } m) session.SimpleAudioVolume.Mute = m;
                    return;
                }
                throw new ProtocolException(ErrorCodes.Unavailable, "The audio session is no longer available.");
            }
            catch (COMException) { throw new ProtocolException(ErrorCodes.Unavailable, "Audio device unavailable."); }
        }
    }
}
