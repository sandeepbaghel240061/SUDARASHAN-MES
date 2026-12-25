using System.Text.RegularExpressions;
using MES.Shared.Help;

namespace MES.UnitTests.Help;

public partial class HelpCatalogTests
{
    [GeneratedRegex("^@page\\s+\"(?<route>[^\"]+)\"", RegexOptions.Multiline)]
    private static partial Regex PageDirectiveRegex();

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "SUDARASHAN-MES.sln")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private static IEnumerable<string> RoutesOfApplication(string projectFolderName)
    {
        var projectFolder = Path.Combine(FindRepositoryRoot(), "src", projectFolderName);
        foreach (var razorFile in Directory.EnumerateFiles(projectFolder, "*.razor", SearchOption.AllDirectories))
        {
            var fileText = File.ReadAllText(razorFile);
            foreach (Match match in PageDirectiveRegex().Matches(fileText))
            {
                yield return match.Groups["route"].Value;
            }
        }
    }

    [Fact]
    public void Every_portal_page_has_a_help_topic()
    {
        var routesWithoutHelp = RoutesOfApplication("MES.Web")
            .Where(route => HelpCatalog.Find(route, HelpApplication.Portal) is null)
            .ToList();

        routesWithoutHelp.ShouldBeEmpty("These portal pages have no help topic: " + string.Join(", ", routesWithoutHelp));
    }

    [Fact]
    public void Every_process_builder_page_has_a_help_topic()
    {
        var routesWithoutHelp = RoutesOfApplication("MES.ProcessBuilder")
            .Where(route => HelpCatalog.Find(route, HelpApplication.ProcessBuilder) is null)
            .ToList();

        routesWithoutHelp.ShouldBeEmpty("These builder pages have no help topic: " + string.Join(", ", routesWithoutHelp));
    }

    [Fact]
    public void Every_global_process_manager_page_has_a_help_topic()
    {
        var routesWithoutHelp = RoutesOfApplication("MES.GlobalProcessManager")
            .Where(route => HelpCatalog.Find(route, HelpApplication.GlobalProcessManager) is null)
            .ToList();

        routesWithoutHelp.ShouldBeEmpty("These Global Process Manager pages have no help topic: " + string.Join(", ", routesWithoutHelp));
    }

    [Fact]
    public void Every_configuration_manager_page_has_a_help_topic()
    {
        var routesWithoutHelp = RoutesOfApplication("MES.ConfigurationManager")
            .Where(route => HelpCatalog.Find(route, HelpApplication.ConfigurationManager) is null)
            .ToList();

        routesWithoutHelp.ShouldBeEmpty("These Configuration Manager pages have no help topic: " + string.Join(", ", routesWithoutHelp));
    }

    [Fact]
    public void The_portal_no_longer_has_deployment_pages()
    {
        RoutesOfApplication("MES.Web")
            .Where(route => route.StartsWith("/deployment", StringComparison.OrdinalIgnoreCase))
            .ShouldBeEmpty("The Global Process Manager is a separate application now.");
    }

    [Fact]
    public void Every_topic_explains_its_screen_with_steps_and_a_demo_example()
    {
        foreach (var topic in HelpCatalog.Topics)
        {
            topic.Purpose.ShouldNotBeNullOrWhiteSpace(topic.Title);
            topic.Operations.ShouldNotBeEmpty(topic.Title);
            topic.Operations.ShouldAllBe(operation => operation.Steps.Count > 0, topic.Title);
            topic.DemoExample.ShouldNotBeNullOrWhiteSpace(topic.Title);
        }
    }

    [Fact]
    public void A_route_with_a_parameter_finds_its_topic_and_the_most_specific_topic_wins()
    {
        var detail = HelpCatalog.Find("/master-data/products/3f2b6c1e-0000-0000-0000-000000000001?tab=revisions");
        var list = HelpCatalog.Find("/master-data/products/");

        detail!.Title.ShouldBe("Product detail and revisions");
        list!.Title.ShouldBe("Product master");
    }

    [Fact]
    public void The_two_applications_keep_their_own_topic_for_the_same_route()
    {
        HelpCatalog.Find("/", HelpApplication.Portal)!.Title.ShouldBe("Enterprise overview");
        HelpCatalog.Find("/", HelpApplication.ProcessBuilder)!.Title.ShouldBe("Process Designer");
    }

    [Fact]
    public void Html_output_encodes_the_text_so_it_cannot_inject_markup()
    {
        var topic = HelpTopicBuilder
            .For("/x", "<script>alert(1)</script>", "Purpose & more")
            .Operation("Do <b>it</b>", "Step <i>one</i>")
            .Example("a < b")
            .Build();

        var html = HelpHtmlRenderer.RenderFragment(topic);

        html.ShouldNotContain("<script>");
        html.ShouldNotContain("<b>it</b>");
        html.ShouldContain("&lt;script&gt;");
        html.ShouldContain("Purpose &amp; more");
    }

    [Fact]
    public void Html_page_is_a_complete_document_with_steps_fields_and_example()
    {
        var topic = HelpCatalog.Find("/master-data/materials")!;

        var page = HelpHtmlRenderer.RenderPage(topic);

        page.ShouldStartWith("<!DOCTYPE html>");
        page.ShouldContain("<ol>");
        page.ShouldContain("<table class=\"fields\">");
        page.ShouldContain(DemoDataSet.SteelBarMaterialCode);
    }
}
