using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MES.Licensing;

public sealed record LicenceVerification(bool IsValid, LicencePayload? Payload, LicenceEnvelope? Envelope, string Message)
{
    public static LicenceVerification Failed(string message) => new(false, null, null, message);
}

/// <summary>Checks the signature of a licence file with the public key of the licence authority. Contains no signing code.</summary>
public static class LicenceVerifier
{
    public static LicenceVerification Verify(string licenceFileText, string authorityPublicKeyPem)
    {
        if (string.IsNullOrWhiteSpace(licenceFileText))
        {
            return LicenceVerification.Failed("The licence file is empty.");
        }

        LicenceEnvelope? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<LicenceEnvelope>(licenceFileText, LicenceJson.Options);
        }
        catch (JsonException)
        {
            return LicenceVerification.Failed("The file is not a SUDARASHAN-MES licence file.");
        }
        if (envelope is null || envelope.Format != LicenceEnvelope.CurrentFormat
            || string.IsNullOrEmpty(envelope.Payload) || string.IsNullOrEmpty(envelope.Signature))
        {
            return LicenceVerification.Failed("The file is not a SUDARASHAN-MES licence file (format not recognised).");
        }

        byte[] payloadBytes;
        byte[] signatureBytes;
        try
        {
            payloadBytes = Convert.FromBase64String(envelope.Payload);
            signatureBytes = Convert.FromBase64String(envelope.Signature);
        }
        catch (FormatException)
        {
            return LicenceVerification.Failed("The licence file is damaged (it cannot be read).");
        }

        try
        {
            using var publicKey = ECDsa.Create();
            publicKey.ImportFromPem(authorityPublicKeyPem);
            var signatureIsGenuine = publicKey.VerifyData(payloadBytes, signatureBytes, HashAlgorithmName.SHA256);
            if (!signatureIsGenuine)
            {
                return LicenceVerification.Failed(
                    "The signature of the licence is not valid: the file was changed, or it was not issued by the licence authority this installation trusts.");
            }
        }
        catch (Exception exception) when (exception is CryptographicException or ArgumentException)
        {
            return LicenceVerification.Failed("The trusted licence authority key of this installation cannot be used: " + exception.Message);
        }

        LicencePayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<LicencePayload>(Encoding.UTF8.GetString(payloadBytes), LicenceJson.Options);
        }
        catch (JsonException)
        {
            return LicenceVerification.Failed("The licence content cannot be read.");
        }
        if (payload is null)
        {
            return LicenceVerification.Failed("The licence content is empty.");
        }
        return new LicenceVerification(true, payload, envelope, "The signature is valid.");
    }

    /// <summary>A short fingerprint of a public key, shown to people so that they can compare keys.</summary>
    public static string Fingerprint(string publicKeyPem)
    {
        using var publicKey = ECDsa.Create();
        publicKey.ImportFromPem(publicKeyPem);
        var hash = SHA256.HashData(publicKey.ExportSubjectPublicKeyInfo());
        return Convert.ToHexString(hash)[..16];
    }

    public static string Encode(LicencePayload payload)
    {
        return Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(payload, LicenceJson.Options));
    }
}
