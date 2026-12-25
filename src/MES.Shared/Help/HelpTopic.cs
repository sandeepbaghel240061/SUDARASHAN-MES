namespace MES.Shared.Help;

/// <summary>One thing a user can do on a screen, with the steps to do it.</summary>
public sealed record HelpOperation(string Name, IReadOnlyList<string> Steps);

/// <summary>Explanation of one field or column on a screen.</summary>
public sealed record HelpField(string Name, string Meaning);

/// <summary>
/// The help text of one screen: what it is for, how to perform each operation, what the fields mean and a worked
/// example that uses the demo data set (see <see cref="DemoDataSet"/>).
/// </summary>
/// <summary>The application a help topic belongs to; both apps have routes such as "/".</summary>
public enum HelpApplication
{
    Portal,
    ProcessBuilder,
    GlobalProcessManager,
    ConfigurationManager,
    LicenceCreator,
}

public sealed record HelpTopic(
    IReadOnlyList<string> Routes,
    string Title,
    string Purpose,
    IReadOnlyList<HelpOperation> Operations,
    IReadOnlyList<HelpField> Fields,
    string DemoExample,
    HelpApplication Application = HelpApplication.Portal);
