using System.Security.Cryptography;
using MES.Licensing;

namespace MES.LicenceCreator.Services;

/// <summary>The key pair of the licence authority. The private key is stored encrypted with a passphrase and used only to sign.</summary>
public sealed class AuthorityKeyService(CreatorStorage storage)
{
    public const int MinimumPassphraseLength = 12;

    public bool HasKeyPair => File.Exists(storage.PrivateKeyPath) && File.Exists(storage.PublicKeyPath);

    public string PublicKeyPem => File.Exists(storage.PublicKeyPath) ? File.ReadAllText(storage.PublicKeyPath) : "";

    public string Fingerprint => PublicKeyPem.Length == 0 ? "" : LicenceVerifier.Fingerprint(PublicKeyPem);

    /// <summary>Creates the key pair once. An existing key pair is never replaced: licences already issued depend on it.</summary>
    public (bool Succeeded, string Message) Generate(string passphrase)
    {
        if (HasKeyPair)
        {
            return (false, "A key pair already exists. It is never replaced, because every licence issued so far depends on it.");
        }
        if ((passphrase ?? "").Length < MinimumPassphraseLength)
        {
            return (false, $"The passphrase must have at least {MinimumPassphraseLength} characters. It protects the private key; if it is lost, no more licences can be issued.");
        }

        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var encryptedPrivateKey = key.ExportEncryptedPkcs8PrivateKeyPem(
            passphrase,
            new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 600_000));
        var publicKey = key.ExportSubjectPublicKeyInfoPem();

        Directory.CreateDirectory(storage.AuthorityDirectory);
        File.WriteAllText(storage.PrivateKeyPath, encryptedPrivateKey);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(storage.PrivateKeyPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
        File.WriteAllText(storage.PublicKeyPath, publicKey);
        return (true, "The key pair was created. Send the public key file (licence-authority.pem) to your customers' administrators once; keep a backup of the private key file and remember the passphrase.");
    }

    /// <summary>Unlocks the private key for one signing. Returns null when there is no key or the passphrase is wrong.</summary>
    public ECDsa? Unlock(string passphrase)
    {
        if (!File.Exists(storage.PrivateKeyPath))
        {
            return null;
        }
        var key = ECDsa.Create();
        try
        {
            key.ImportFromEncryptedPem(File.ReadAllText(storage.PrivateKeyPath), passphrase);
            return key;
        }
        catch (CryptographicException)
        {
            key.Dispose();
            return null;
        }
    }
}
