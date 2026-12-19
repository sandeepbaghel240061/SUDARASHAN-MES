using MES.Domain.ProcessEngine;
using MES.ProcessBuilder.Services;
using MES.ProcessEngine;

namespace MES.ProcessBuilder.Components.Designer;

/// <summary>One open process in the editor (one document tab): its design, selection state and debugger markers.</summary>
public sealed class ProcessDocument
{
    public ProcessDocument(ProcessDefinitionDto definition, GraphEditor editor)
    {
        Definition = definition;
        Editor = editor;
    }

    public ProcessDefinitionDto Definition { get; set; }

    public GraphEditor Editor { get; }

    /// <summary>The version of the process record the next save must send (optimistic concurrency).</summary>
    public Guid DefinitionVersion { get; set; }

    /// <summary>Live editing: the version this document has announced to the others (null: not joined).</summary>
    public int? CollaborationVersion { get; set; }

    /// <summary>Live editing: the last design both sides are known to have (the base of the merge).</summary>
    public string BaseJson { get; set; } = string.Empty;

    /// <summary>Live editing: the last design this person sent or received, so it is not sent again.</summary>
    public string LastPublishedJson { get; set; } = string.Empty;

    public string? LastSelectedNodeId { get; set; }

    public int OpenVersionNumber { get; set; }

    public ProcessVersionStatus OpenStatus { get; set; }

    /// <summary>A draft is the "checked out" version: only a draft can be edited.</summary>
    public bool IsDraft => OpenStatus == ProcessVersionStatus.Draft;

    public HashSet<string> Breakpoints { get; } = [];

    public DebugState DebugState { get; set; } = DebugState.None;

    public List<GraphIssueDto> Issues { get; set; } = [];

    public double Zoom { get; set; } = 1.0;

    public bool ConnectMode { get; set; }

    public string? ConnectionSourceId { get; set; }

    public string? EditedDescription { get; set; }

    public string? EditedCategory { get; set; }

    public string Code => Definition.Code;
}
