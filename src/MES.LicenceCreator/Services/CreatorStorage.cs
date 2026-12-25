namespace MES.LicenceCreator.Services;

/// <summary>
/// Where the Licence Creator keeps its files. The default is a folder of the signed-in Windows user, outside every
/// MES installation and outside the source code. Set MES_LICENCE_CREATOR_DIRECTORY to use another folder (back it up:
/// without the private key in it no new licence can be issued).
/// </summary>
public sealed class CreatorStorage(string rootDirectory)
{
    public const string DirectoryEnvironmentVariable = "MES_LICENCE_CREATOR_DIRECTORY";

    public string RootDirectory { get; } = rootDirectory;
    public string AuthorityDirectory => Path.Combine(RootDirectory, "authority");
    public string PrivateKeyPath => Path.Combine(AuthorityDirectory, "private-key.encrypted.pem");
    public string PublicKeyPath => Path.Combine(AuthorityDirectory, "licence-authority.pem");
    public string CustomersPath => Path.Combine(RootDirectory, "customers.json");
    public string IssuedDirectory => Path.Combine(RootDirectory, "issued");
    public string IssuedRegisterPath => Path.Combine(RootDirectory, "issued-register.json");

    public static CreatorStorage FromEnvironment()
    {
        var configured = Environment.GetEnvironmentVariable(DirectoryEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return new CreatorStorage(Path.GetFullPath(configured));
        }
        var baseDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(baseDirectory))
        {
            baseDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }
        return new CreatorStorage(Path.Combine(baseDirectory, "Sudarshan", "LicenceCreator"));
    }
}
