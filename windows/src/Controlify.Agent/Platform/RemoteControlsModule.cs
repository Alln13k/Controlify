using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Controlify.Core.Modules;
using Controlify.Protocol;

namespace Controlify.Agent.Platform;

public sealed class RemoteControlsModule : IAgentModule
{
    public string Id => "controls";
    public int Version => 1;
    private static readonly Dictionary<string, byte[]> Actions = new()
    {
        ["playPause"] = [0xB3], ["next"] = [0xB0], ["previous"] = [0xB1],
        ["copy"] = [0x11, 0x43], ["paste"] = [0x11, 0x56],
        ["undo"] = [0x11, 0x5A], ["save"] = [0x11, 0x53],
        ["desktop"] = [0x5B, 0x44], ["taskView"] = [0x5B, 0x09],
        ["screenshot"] = [0x5B, 0x10, 0x53], ["search"] = [0x5B, 0x53]
    };
    public void Configure(IModuleBuilder builder) => builder.Method("controls.execute", (context, _) =>
    {
        var action = context.Params.RequireString("action", 32);
        if (!Actions.TryGetValue(action, out var keys))
            throw new ProtocolException(ErrorCodes.BadRequest, "Action inconnue.");
        var inputs = keys.Select(k => Key(k, 0)).Concat(keys.Reverse().Select(k => Key(k, 2))).ToArray();
        if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) != inputs.Length)
            throw new ProtocolException(ErrorCodes.BadRequest, "Windows a refusé le raccourci. Vérifiez la session active et les privilèges de l'application cible.");
        return ValueTask.FromResult<JsonNode?>(new JsonObject { ["executed"] = action });
    });
    private static Input Key(byte code, uint flags) => new() { Type = 1, Data = new InputUnion { Keyboard = new KeyboardInput { Vk = code, Flags = flags } } };
    [StructLayout(LayoutKind.Sequential)] private struct Input { public uint Type; public InputUnion Data; }
    [StructLayout(LayoutKind.Explicit)] private struct InputUnion { [FieldOffset(0)] public KeyboardInput Keyboard; [FieldOffset(0)] public MouseInput Mouse; }
    [StructLayout(LayoutKind.Sequential)] private struct KeyboardInput { public ushort Vk, Scan; public uint Flags, Time; public UIntPtr Extra; }
    [StructLayout(LayoutKind.Sequential)] private struct MouseInput { public int X, Y; public uint Data, Flags, Time; public UIntPtr Extra; }
    [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint count, Input[] inputs, int size);
}
