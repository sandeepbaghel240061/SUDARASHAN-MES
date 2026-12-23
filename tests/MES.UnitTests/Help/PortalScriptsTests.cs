using System.Text.RegularExpressions;
using MES.Shared.Help;

namespace MES.UnitTests.Help;

public partial class PortalScriptsTests
{
    [GeneratedRegex("Assets\\[\"(?<path>js/[^\"]+)\"\\]")]
    private static partial Regex ScriptReferenceRegex();

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "SUDARASHAN-MES.sln")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    [Fact]
    public void Every_script_loaded_by_the_portal_page_exists()
    {
        var webProjectFolder = Path.Combine(FindRepositoryRoot(), "src", "MES.Web");
        var appRazorText = File.ReadAllText(Path.Combine(webProjectFolder, "Components", "App.razor"));

        var referencedScripts = ScriptReferenceRegex().Matches(appRazorText).Select(match => match.Groups["path"].Value).ToList();

        referencedScripts.ShouldNotBeEmpty();
        foreach (var scriptPath in referencedScripts)
        {
            File.Exists(Path.Combine(webProjectFolder, "wwwroot", scriptPath)).ShouldBeTrue("Missing script " + scriptPath);
        }
    }

    [Fact]
    public void Every_helper_script_is_loaded_by_the_portal_page()
    {
        var webProjectFolder = Path.Combine(FindRepositoryRoot(), "src", "MES.Web");
        var appRazorText = File.ReadAllText(Path.Combine(webProjectFolder, "Components", "App.razor"));

        // Scripts that a component imports on demand as an ES module are not part of the page-wide script set.
        var onDemandModuleFileNames = new[] { "model-viewer.js" };

        foreach (var scriptFile in Directory.EnumerateFiles(Path.Combine(webProjectFolder, "wwwroot", "js"), "*.js"))
        {
            if (onDemandModuleFileNames.Contains(Path.GetFileName(scriptFile)))
            {
                continue;
            }

            appRazorText.ShouldContain("js/" + Path.GetFileName(scriptFile));
        }
    }

    [Fact]
    public void Portal_tools_have_a_help_topic()
    {
        var topic = HelpCatalog.Find("/help/portal-tools");

        topic.ShouldNotBeNull();
        topic.Operations.ShouldNotBeEmpty();
    }
}
