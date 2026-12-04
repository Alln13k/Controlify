using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Controlify.Core.Hosting;

namespace Controlify.Core.Security;

/// <summary>The self-signed TLS certificate of the agent. Clients pin <see cref="Fingerprint"/>.</summary>
public sealed class AgentCertificate : IDisposable
{
    private AgentCertificate(X509Certificate2 certificate)
    {
        Certificate = certificate;
        Fingerprint = ComputeFingerprint(certificate);
    }

    public X509Certificate2 Certificate { get; }

    /// <summary>SHA-256 of the certificate DER, lowercase hex (64 chars).</summary>
    public string Fingerprint { get; }

    public static string ComputeFingerprint(X509Certificate2 certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);
        return Convert.ToHexStringLower(SHA256.HashData(certificate.RawData));
    }

    public static AgentCertificate LoadOrCreate(AgentPaths paths, string agentId, ISecretProtector protector, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(protector);
        ArgumentNullException.ThrowIfNull(time);

        if (File.Exists(paths.CertificateFile))
        {
            try
            {
                var pfx = protector.Unprotect(File.ReadAllBytes(paths.CertificateFile));
                var loaded = X509CertificateLoader.LoadPkcs12(pfx, password: null, X509KeyStorageFlags.UserKeySet);
                if (loaded.HasPrivateKey && loaded.NotAfter > time.GetUtcNow().AddDays(30))
                {
                    return new AgentCertificate(loaded);
                }

                loaded.Dispose();
            }
            catch (CryptographicException)
            {
                // Unreadable (e.g. profile restored on another PC): regenerate. Tablets will need to pair again.
            }
        }

        var created = Create(agentId, time);
        File.WriteAllBytes(paths.CertificateFile, protector.Protect(created.Export(X509ContentType.Pkcs12)));
        return new AgentCertificate(created);
    }

    private static X509Certificate2 Create(string agentId, TimeProvider time)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest($"CN=Controlify Agent {agentId}", key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], false));
        var now = time.GetUtcNow();
        using var ephemeral = request.CreateSelfSigned(now.AddDays(-1), now.AddYears(10));
        // Round-trip through PKCS#12 so the private key is usable by SslStream on every platform.
        return X509CertificateLoader.LoadPkcs12(ephemeral.Export(X509ContentType.Pkcs12), password: null, X509KeyStorageFlags.UserKeySet);
    }

    public void Dispose() => Certificate.Dispose();
}
