namespace MES.Shared.Help;

/// <summary>Small fluent builder that keeps the topic files short and readable.</summary>
public sealed class HelpTopicBuilder
{
    private readonly List<string> _routes;
    private readonly string _title;
    private readonly string _purpose;
    private readonly List<HelpOperation> _operations = [];
    private readonly List<HelpField> _fields = [];
    private string _demoExample = "";
    private HelpApplication _application = HelpApplication.Portal;

    private HelpTopicBuilder(IEnumerable<string> routes, string title, string purpose)
    {
        _routes = routes.ToList();
        _title = title;
        _purpose = purpose;
    }

    public static HelpTopicBuilder For(string route, string title, string purpose)
    {
        return new HelpTopicBuilder([route], title, purpose);
    }

    public static HelpTopicBuilder For(string[] routes, string title, string purpose)
    {
        return new HelpTopicBuilder(routes, title, purpose);
    }

    /// <summary>Adds an operation. Steps are written in the order the user performs them.</summary>
    public HelpTopicBuilder Operation(string name, params string[] steps)
    {
        _operations.Add(new HelpOperation(name, steps));
        return this;
    }

    public HelpTopicBuilder Field(string name, string meaning)
    {
        _fields.Add(new HelpField(name, meaning));
        return this;
    }

    public HelpTopicBuilder Example(string demoExample)
    {
        _demoExample = demoExample;
        return this;
    }

    public HelpTopicBuilder InApplication(HelpApplication application)
    {
        _application = application;
        return this;
    }

    public HelpTopic Build()
    {
        return new HelpTopic(_routes, _title, _purpose, _operations, _fields, _demoExample, _application);
    }
}
