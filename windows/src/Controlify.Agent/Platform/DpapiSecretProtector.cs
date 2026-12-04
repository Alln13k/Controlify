using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using Controlify.Core.Security;

namespace Controlify.Agent.Platform;

/// <summary>Encrypts the agent private key with DPAPI, bound to the current Windows user.</summary>
[SupportedOSPlatform("windows")]
internal sealed class DpapiSecretProtector : ISecretProtector
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Controlify.Agent.Certificate.v1");

    public byte[] Protect(byte[] data) => ProtectedData.Protect(data, Entropy, DataProtectionScope.CurrentUser);

    public byte[] Unprotect(byte[] data) => ProtectedData.Unprotect(data, Entropy, DataProtectionScope.CurrentUser);
}
