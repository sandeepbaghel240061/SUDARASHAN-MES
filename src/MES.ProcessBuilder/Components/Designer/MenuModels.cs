namespace MES.ProcessBuilder.Components.Designer;

/// <summary>An entry of a menu. A separator has no label and does nothing.</summary>
public sealed record MenuCommand(string Label, Func<Task>? Execute = null, bool Enabled = true, string? Shortcut = null, bool IsSeparator = false)
{
    public static MenuCommand Separator { get; } = new(string.Empty, null, false, null, true);
}

public sealed record MenuGroup(string Title, IReadOnlyList<MenuCommand> Commands);
