using MES.Domain.Common;
using MES.Domain.Custom;
using MES.Shared.Security;

namespace MES.ProcessEngine.Custom.Projects;

/// <summary>A reference from a project to a custom table, function, operation or form.</summary>
public sealed class ProjectItemReference
{
    public CustomKind Kind { get; set; }
    public string Code { get; set; } = string.Empty;
}

public enum ProjectMenuKind
{
    /// <summary>Opens a custom form. Target: form code.</summary>
    Form = 1,
    /// <summary>Shows the rows of a custom table. Target: table code.</summary>
    Table = 2,
    /// <summary>Shows a dashboard of the project. Target: dashboard code.</summary>
    Dashboard = 3,
    /// <summary>Starts a process. Target: process code.</summary>
    Process = 4,
    /// <summary>Opens a page of this portal. Target: a path that starts with a single "/".</summary>
    Link = 5,
}

public sealed class ProjectMenuEntry
{
    /// <summary>The short name used in the address of the screen.</summary>
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    /// <summary>Entries with the same group are shown together in the menu.</summary>
    public string? Group { get; set; }
    public ProjectMenuKind Kind { get; set; } = ProjectMenuKind.Form;
    public string Target { get; set; } = string.Empty;
    /// <summary>A permission name the person needs to see the entry (empty: custom.submit is enough).</summary>
    public string? RequiredPermission { get; set; }
}

public enum ProjectAggregate
{
    Count = 1,
    Sum = 2,
    Average = 3,
    Minimum = 4,
    Maximum = 5,
}

/// <summary>One number on a dashboard: an aggregate over the rows of a custom table.</summary>
public sealed class ProjectDashboardTile
{
    public string Title { get; set; } = string.Empty;
    public string Table { get; set; } = string.Empty;
    public ProjectAggregate Aggregate { get; set; } = ProjectAggregate.Count;
    /// <summary>A number column (not needed for Count).</summary>
    public string? Column { get; set; }
    /// <summary>Only rows whose FilterColumn equals FilterValue are used (both empty: all rows).</summary>
    public string? FilterColumn { get; set; }
    public string? FilterValue { get; set; }
    /// <summary>When set, the tile is a Pareto: the rows are grouped by this column and ranked (Count or Sum per group).</summary>
    public string? GroupByColumn { get; set; }
}

public sealed class ProjectDashboard
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<ProjectDashboardTile> Tiles { get; set; } = [];
}

public sealed class ProjectSetting
{
    public string Name { get; set; } = string.Empty;
    public string? Value { get; set; }
    public string? Description { get; set; }
}

/// <summary>The definition of a project (the body of a custom item of the kind Project).</summary>
public sealed class CustomProjectBody
{
    /// <summary>The template the project was started from (informational).</summary>
    public string? Template { get; set; }
    public List<ProjectItemReference> Items { get; set; } = [];
    public List<string> Processes { get; set; } = [];
    public List<string> Rules { get; set; } = [];
    public List<ProjectMenuEntry> Menu { get; set; } = [];
    public List<ProjectDashboard> Dashboards { get; set; } = [];
    public List<ProjectSetting> Settings { get; set; } = [];
}

/// <summary>Checks the structure of a project definition when a draft is saved. Whether the referenced items exist is checked when it is published.</summary>
public static class ProjectValidation
{
    public const int MaximumItems = 300;
    public const int MaximumMenuEntries = 100;
    public const int MaximumDashboards = 20;
    public const int MaximumTilesPerDashboard = 24;
    public const int MaximumSettings = 100;

    public static void Validate(CustomProjectBody body)
    {
        if (body.Items.Count > MaximumItems || body.Processes.Count > MaximumItems || body.Rules.Count > MaximumItems)
        {
            throw new DomainException($"A project can hold at most {MaximumItems} items of each kind.");
        }
        foreach (var item in body.Items)
        {
            if (item.Kind == CustomKind.Project)
            {
                throw new DomainException("A project cannot contain another project.");
            }
            Guard.Code(item.Code, "Item code");
        }
        if (body.Items.GroupBy(item => (item.Kind, item.Code.ToUpperInvariant())).Any(group => group.Count() > 1))
        {
            throw new DomainException("An item is listed twice.");
        }
        foreach (var processCode in body.Processes)
        {
            Guard.Code(processCode, "Process code");
        }
        foreach (var ruleCode in body.Rules)
        {
            Guard.Code(ruleCode, "Rule code");
        }
        ValidateDashboards(body);
        ValidateMenu(body);
        if (body.Settings.Count > MaximumSettings)
        {
            throw new DomainException($"A project can hold at most {MaximumSettings} settings.");
        }
        var settingNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var setting in body.Settings)
        {
            RequireName(setting.Name, "Setting name");
            if (!settingNames.Add(setting.Name))
            {
                throw new DomainException($"Setting '{setting.Name}' is used twice.");
            }
        }
    }

    private static void ValidateDashboards(CustomProjectBody body)
    {
        if (body.Dashboards.Count > MaximumDashboards)
        {
            throw new DomainException($"A project can hold at most {MaximumDashboards} dashboards.");
        }
        var dashboardCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var dashboard in body.Dashboards)
        {
            RequireName(dashboard.Code, "Dashboard code");
            if (!dashboardCodes.Add(dashboard.Code))
            {
                throw new DomainException($"Dashboard '{dashboard.Code}' is used twice.");
            }
            if (string.IsNullOrWhiteSpace(dashboard.Title))
            {
                throw new DomainException($"Dashboard '{dashboard.Code}' needs a title.");
            }
            if (dashboard.Tiles.Count is 0 or > MaximumTilesPerDashboard)
            {
                throw new DomainException($"Dashboard '{dashboard.Code}' needs 1 to {MaximumTilesPerDashboard} tiles.");
            }
            foreach (var tile in dashboard.Tiles)
            {
                if (string.IsNullOrWhiteSpace(tile.Title))
                {
                    throw new DomainException($"A tile of dashboard '{dashboard.Code}' has no title.");
                }
                Guard.Code(tile.Table, "Tile table");
                if (tile.Aggregate != ProjectAggregate.Count && string.IsNullOrWhiteSpace(tile.Column))
                {
                    throw new DomainException($"Tile '{tile.Title}': {tile.Aggregate} needs a number column.");
                }
                if (!string.IsNullOrWhiteSpace(tile.GroupByColumn) && tile.Aggregate is not (ProjectAggregate.Count or ProjectAggregate.Sum))
                {
                    throw new DomainException($"Tile '{tile.Title}': a Pareto ranks by Count or Sum.");
                }
                if (string.IsNullOrWhiteSpace(tile.FilterColumn) != string.IsNullOrWhiteSpace(tile.FilterValue))
                {
                    throw new DomainException($"Tile '{tile.Title}': give both the filter column and the filter value, or neither.");
                }
            }
        }
    }

    private static void ValidateMenu(CustomProjectBody body)
    {
        if (body.Menu.Count > MaximumMenuEntries)
        {
            throw new DomainException($"A project can hold at most {MaximumMenuEntries} menu entries.");
        }
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in body.Menu)
        {
            RequireName(entry.Key, "Menu key");
            if (!keys.Add(entry.Key))
            {
                throw new DomainException($"Menu key '{entry.Key}' is used twice.");
            }
            if (string.IsNullOrWhiteSpace(entry.Title))
            {
                throw new DomainException($"Menu entry '{entry.Key}' needs a title.");
            }
            if (string.IsNullOrWhiteSpace(entry.Target))
            {
                throw new DomainException($"Menu entry '{entry.Key}' needs a target.");
            }
            if (!string.IsNullOrWhiteSpace(entry.RequiredPermission)
                && !Permissions.All.Any(descriptor => string.Equals(descriptor.Name, entry.RequiredPermission, StringComparison.OrdinalIgnoreCase)))
            {
                throw new DomainException($"Menu entry '{entry.Key}': permission '{entry.RequiredPermission}' does not exist.");
            }
            switch (entry.Kind)
            {
                case ProjectMenuKind.Link:
                    // Only pages of this portal: no other site, no script address.
                    if (!entry.Target.StartsWith('/') || entry.Target.StartsWith("//") || entry.Target.Contains('\\') || entry.Target.Contains(':'))
                    {
                        throw new DomainException($"Menu entry '{entry.Key}': a link must be a page of this portal, for example /orders.");
                    }
                    break;
                case ProjectMenuKind.Form:
                    RequireItem(body, CustomKind.Form, entry);
                    break;
                case ProjectMenuKind.Table:
                    RequireItem(body, CustomKind.Table, entry);
                    break;
                case ProjectMenuKind.Process:
                    if (!body.Processes.Contains(entry.Target, StringComparer.OrdinalIgnoreCase))
                    {
                        throw new DomainException($"Menu entry '{entry.Key}': process '{entry.Target}' is not part of the project.");
                    }
                    break;
                case ProjectMenuKind.Dashboard:
                    if (!body.Dashboards.Any(dashboard => string.Equals(dashboard.Code, entry.Target, StringComparison.OrdinalIgnoreCase)))
                    {
                        throw new DomainException($"Menu entry '{entry.Key}': dashboard '{entry.Target}' does not exist in the project.");
                    }
                    break;
            }
        }
    }

    private static void RequireItem(CustomProjectBody body, CustomKind kind, ProjectMenuEntry entry)
    {
        if (!body.Items.Any(item => item.Kind == kind && string.Equals(item.Code, entry.Target, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"Menu entry '{entry.Key}': {kind.ToString().ToLowerInvariant()} '{entry.Target}' is not part of the project.");
        }
    }

    private static void RequireName(string? name, string what)
    {
        if (!CustomValidation.IsValidIdentifier(name))
        {
            throw new DomainException($"{what} '{name}' is invalid: use letters, digits and '_', start with a letter, at most 50 characters.");
        }
    }
}
