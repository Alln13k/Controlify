namespace Controlify.Core.Security;

/// <summary>Protects secrets at rest (the agent private key). Windows uses DPAPI (current user).</summary>
public interface ISecretProtector
{
    byte[] Protect(byte[] data);
    byte[] Unprotect(byte[] data);
}

/// <summary>No-op protector for development hosts. Relies on file-system permissions only.</summary>
public sealed class PlainSecretProtector : ISecretProtector
{
    public byte[] Protect(byte[] data) => data;
    public byte[] Unprotect(byte[] data) => data;
}
