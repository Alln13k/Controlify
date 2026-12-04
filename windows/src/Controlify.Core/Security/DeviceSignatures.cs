using System.Security.Cryptography;
using System.Text;
using Controlify.Protocol;

namespace Controlify.Core.Security;

/// <summary>Verifies device signatures: ECDSA P-256, SHA-256, DER (as produced by Android Keystore).</summary>
public static class DeviceSignatures
{
    /// <summary>Validates and normalises a device public key (B64U SubjectPublicKeyInfo DER).</summary>
    public static bool IsValidPublicKey(string publicKeyB64U)
    {
        if (!Base64Url.TryDecode(publicKeyB64U, out var spki) || spki.Length > 512)
        {
            return false;
        }

        try
        {
            using var ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(spki, out var read);
            return read == spki.Length && ecdsa.KeySize == 256;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    public static bool Verify(string publicKeyB64U, string payload, string signatureB64U)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (!Base64Url.TryDecode(publicKeyB64U, out var spki) || !Base64Url.TryDecode(signatureB64U, out var signature) || signature.Length > 128)
        {
            return false;
        }

        try
        {
            using var ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(spki, out _);
            if (ecdsa.KeySize != 256)
            {
                return false;
            }

            return ecdsa.VerifyData(Encoding.UTF8.GetBytes(payload), signature, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
