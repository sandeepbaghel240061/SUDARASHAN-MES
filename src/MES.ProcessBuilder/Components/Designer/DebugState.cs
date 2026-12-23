namespace MES.ProcessBuilder.Components.Designer;

/// <summary>What the debugger shows on the canvas: where it is paused, what ran and what failed.</summary>
public sealed record DebugState(
    string? PausedNodeId,
    string? FailedNodeId,
    IReadOnlySet<string> VisitedNodeIds,
    string VariablesJson = "{}",
    bool IsPaused = false)
{
    public static DebugState None { get; } = new(null, null, new HashSet<string>());
}
