using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace AgentWars.Host.Transports;

/// <summary>The certificate that a host makes for one run.</summary>
/// <remarks>
/// <para>Purpose: Gives the host something to start a handshake with. Nobody vouches for it, so a client cannot check it the usual way. Both sides put its fingerprint into the sign-in proofs instead.</para>
/// <para>When to use: Make one when a host starts to listen, and dispose it when the host ends. Never store it.</para>
/// <para>Expected outcome: A new key pair and certificate for each run, which is never written to a file.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostCertificate : IDisposable
{
    /// <summary>The certificate, with its private key.</summary>
    /// <remarks>
    /// <para>Purpose: Is what the handshake presents.</para>
    /// <para>When to use: By <see cref="SecureChannel"/> only.</para>
    /// <para>Expected outcome: Set until disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly X509Certificate2 _certificate;

    /// <summary>Wraps a certificate that this class now owns.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the fingerprint with the certificate.</para>
    /// <para>When to use: From <see cref="Create"/>.</para>
    /// <para>Expected outcome: A usable certificate.</para>
    /// </remarks>
    /// <param name="certificate">The certificate, which this class disposes.</param>
    private HostCertificate(X509Certificate2 certificate)
    {
        _certificate = certificate;
        Fingerprint = SHA256.HashData(certificate.RawData);
    }

    /// <summary>The SHA-256 hash of the whole certificate.</summary>
    /// <remarks>
    /// <para>Purpose: Identifies the certificate. The client computes the same hash over the bytes it received, and each side puts it into its proofs.</para>
    /// <para>When to use: When a proof is made or checked on the host's side.</para>
    /// <para>Expected outcome: Thirty-two bytes. Do not change them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public byte[] Fingerprint { get; }

    /// <summary>The certificate for the handshake.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="SecureChannel"/> present it.</para>
    /// <para>When to use: By <see cref="SecureChannel"/> only.</para>
    /// <para>Expected outcome: The certificate, until disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal X509Certificate2 Certificate => _certificate;

    /// <summary>Makes a new certificate.</summary>
    /// <remarks>
    /// <para>Purpose: Makes an ECDSA P-256 certificate that is valid from a day ago for ten years. The certificate that the system makes cannot finish a handshake on Windows, so it is exported and loaded again, in memory, which works on every system.</para>
    /// <para>When to use: Once for each run of a host.</para>
    /// <para>Expected outcome: A certificate with a new key. Nothing is written to a file. Windows keeps the key in the user's key folder until the certificate is disposed.</para>
    /// </remarks>
    /// <param name="time">The clock that dates the certificate.</param>
    /// <exception cref="CryptographicException">The system cannot make or load the key.</exception>
    public static HostCertificate Create(TimeProvider time)
    {
        using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest(SecureChannelSettings.CertificateSubject, key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, critical: true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], critical: false));
        DateTimeOffset now = time.GetUtcNow();
        using X509Certificate2 first = request.CreateSelfSigned(now - SecureChannelSettings.CertificateBackdate, now + SecureChannelSettings.CertificateLifetime);
        byte[] exported = first.Export(X509ContentType.Pfx);
        try
        {
            return new HostCertificate(X509CertificateLoader.LoadPkcs12(exported, null));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(exported);
        }
    }

    /// <summary>Frees the certificate and its key.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the key's life with the run.</para>
    /// <para>When to use: When the host ends.</para>
    /// <para>Expected outcome: The certificate is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => _certificate.Dispose();
}
