namespace MES.Shared.Help;

/// <summary>
/// The one place where help content lives. Topics are written per module in the Topics folder and found by the
/// route of the screen the user is on.
/// </summary>
public static class HelpCatalog
{
    private static readonly Lazy<IReadOnlyList<HelpTopic>> AllTopics = new(BuildAllTopics);

    public static IReadOnlyList<HelpTopic> Topics => AllTopics.Value;

    /// <summary>Finds the topic of a screen. Query string, fragment, case and a trailing slash are ignored.</summary>
    public static HelpTopic? Find(string? pathOrUrl, HelpApplication application = HelpApplication.Portal)
    {
        var requestSegments = SplitIntoSegments(pathOrUrl);
        HelpTopic? bestTopic = null;
        var bestLiteralCount = -1;
        foreach (var topic in Topics.Where(candidate => candidate.Application == application))
        {
            foreach (var route in topic.Routes)
            {
                var routeSegments = SplitIntoSegments(route);
                if (!Matches(routeSegments, requestSegments))
                {
                    continue;
                }
                var literalCount = routeSegments.Count(segment => !IsParameter(segment));
                if (literalCount > bestLiteralCount)
                {
                    bestTopic = topic;
                    bestLiteralCount = literalCount;
                }
            }
        }
        return bestTopic;
    }

    /// <summary>The fallback shown for a screen that has no topic of its own.</summary>
    public static HelpTopic General { get; } = HelpTopicBuilder
        .For("/help/general", "Using SUDARASHAN-MES", "General guidance for every screen.")
        .Operation(
            "Find your way around",
            "Open the menu on the left and pick a module.",
            "Use the Help button in the top bar on any screen to read what the screen does.")
        .Example("Try the demo data: sign in as an administrator in development mode and open Master data, Materials.")
        .Build();

    private static IReadOnlyList<HelpTopic> BuildAllTopics()
    {
        var topics = new List<HelpTopic>();
        topics.AddRange(PlatformTopics.Create());
        topics.AddRange(LicenceCreatorTopics.Create());
        topics.AddRange(MasterDataTopics.Create());
        topics.AddRange(EngineeringTopics.Create());
        topics.AddRange(ProductionTopics.Create());
        topics.AddRange(InventoryTopics.Create());
        topics.AddRange(MachineTopics.Create());
        topics.AddRange(QualityTopics.Create());
        topics.AddRange(MaintenanceWorkforceTopics.Create());
        topics.AddRange(IntegrationTopics.Create());
        topics.AddRange(IndustryTopics.Create());
        topics.AddRange(AnalyticsTopics.Create());
        topics.AddRange(Models3DTopics.Create());
        topics.AddRange(ModelDefectTopics.Create());
        topics.AddRange(ReworkTopics.Create());
        topics.AddRange(ProductProjectTopics.Create());
        topics.AddRange(KittingTopics.Create());
        topics.AddRange(ManufacturingGapTopics.Create());
        topics.AddRange(ReasonCodeTopics.Create());
        topics.AddRange(DeploymentTopics.Create());
        topics.AddRange(ProcessBuilderTopics.Create());
        topics.AddRange(CustomFormTopics.Create());
        topics.AddRange(ConfigurationTopics.Create());
        return topics;
    }

    private static bool Matches(string[] routeSegments, string[] requestSegments)
    {
        if (routeSegments.Length != requestSegments.Length)
        {
            return false;
        }
        for (var index = 0; index < routeSegments.Length; index++)
        {
            if (IsParameter(routeSegments[index]))
            {
                continue;
            }
            if (!string.Equals(routeSegments[index], requestSegments[index], StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }
        return true;
    }

    private static bool IsParameter(string segment)
    {
        return segment.StartsWith('{') && segment.EndsWith('}');
    }

    private static string[] SplitIntoSegments(string? pathOrUrl)
    {
        var path = pathOrUrl ?? "";
        if (path.Contains("://") && Uri.TryCreate(path, UriKind.Absolute, out var absoluteUri))
        {
            path = absoluteUri.AbsolutePath;
        }
        var cutIndex = path.IndexOfAny(['?', '#']);
        if (cutIndex >= 0)
        {
            path = path[..cutIndex];
        }
        return path.Split('/', StringSplitOptions.RemoveEmptyEntries);
    }
}
