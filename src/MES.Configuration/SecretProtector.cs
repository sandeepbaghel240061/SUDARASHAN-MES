using Microsoft.AspNetCore.DataProtection;

namespace MES.Configuration;

/// <summary>Encrypts and decrypts secret settings so that the settings file never holds a readable password.</summary>
public interface ISecretProtector
{
    string Protect(string plainText);

    /// <summary>Returns false when the text was not encrypted with the keys of this computer.</summary>
    bool TryUnprotect(string storedValue, out string plainText);
}

/// <summary>
/// Secrets are stored as "enc:v1:" followed by ASP.NET Core Data Protection text. The key ring lives in the keys
/// directory beside the settings file; on Windows it is itself protected with DPAPI for the machine, so every service
/// on the computer can read it and nothing else can.
/// </summary>
public sealed class DataProtectionSecretProtector : ISecretProtector
{
    public const string Prefix = "enc:v1:";
    private const string Purpose = "Sudarshan.MES.Configuration.Secrets.v1";
    private readonly IDataProtector _protector;

    public DataProtectionSecretProtector(string keysDirectory)
    {
        System.IO.Directory.CreateDirectory(keysDirectory);
        RestrictToOwner(keysDirectory);
        var provider = DataProtectionProvider.Create(
            new DirectoryInfo(keysDirectory),
            options =>
            {
                options.SetApplicationName("sudarashan-mes-configuration");
                if (OperatingSystem.IsWindows())
                {
                    options.ProtectKeysWithDpapi(protectToLocalMachine: true);
                }
            });
        _protector = provider.CreateProtector(Purpose);
    }

    public string Protect(string plainText)
    {
        return Prefix + _protector.Protect(plainText);
    }

    public bool TryUnprotect(string storedValue, out string plainText)
    {
        plainText = "";
        if (!storedValue.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return false;
        }
        try
        {
            plainText = _protector.Unprotect(storedValue[Prefix.Length..]);
            return true;
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return false;
        }
    }

    public static bool IsProtected(string? storedValue)
    {
        return storedValue is not null && storedValue.StartsWith(Prefix, StringComparison.Ordinal);
    }

    private static void RestrictToOwner(string directory)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }
}
