using MES.Domain.ProcessEngine;
using MES.ProcessEngine;

namespace MES.ProcessBuilder.Services;

/// <summary>
/// The editing state of one process design: the graph, what is selected, undo and redo, and every change the
/// designer can make (add, move, connect, delete). It has no user interface and does not call the API.
/// </summary>
public sealed class GraphEditor
{
    private const int MaximumUndoSteps = 100;
    private const int NodeWidth = 168;
    private const int NodeHeight = 84;

    private readonly Stack<string> undoStack = new();
    private readonly Stack<string> redoStack = new();

    public GraphEditor(ProcessGraph graph)
    {
        Graph = graph;
    }

    public ProcessGraph Graph { get; private set; }

    public string? SelectedNodeId { get; private set; }

    public string? SelectedEdgeId { get; private set; }

    public bool IsDirty { get; private set; }

    public bool CanUndo => undoStack.Count > 0;

    public bool CanRedo => redoStack.Count > 0;

    public static int Width => NodeWidth;

    public static int Height => NodeHeight;

    public ProcessNode? SelectedNode => SelectedNodeId is null ? null : Graph.FindNode(SelectedNodeId);

    public ProcessEdge? SelectedEdge => SelectedEdgeId is null ? null : Graph.Edges.FirstOrDefault(edge => edge.Id == SelectedEdgeId);

    public void MarkSaved()
    {
        IsDirty = false;
    }

    /// <summary>Puts in a design that merges the changes of another person; undo history and selection are kept.</summary>
    public void ApplyExternal(ProcessGraph graph)
    {
        Graph = graph;
        if (SelectedNodeId is not null && graph.FindNode(SelectedNodeId) is null)
        {
            SelectedNodeId = null;
        }
        if (SelectedEdgeId is not null && !graph.Edges.Any(edge => edge.Id == SelectedEdgeId))
        {
            SelectedEdgeId = null;
        }
        IsDirty = true;
    }

    public void Replace(ProcessGraph graph)
    {
        Graph = graph;
        undoStack.Clear();
        redoStack.Clear();
        SelectedNodeId = null;
        SelectedEdgeId = null;
        IsDirty = false;
    }

    // ---- selection ------------------------------------------------------------------------------

    public void SelectNode(string? nodeId)
    {
        SelectedNodeId = nodeId;
        SelectedEdgeId = null;
    }

    public void SelectEdge(string? edgeId)
    {
        SelectedEdgeId = edgeId;
        SelectedNodeId = null;
    }

    // ---- changes --------------------------------------------------------------------------------

    /// <summary>Remembers the current design so the next change can be undone. Call before changing.</summary>
    public void BeginChange()
    {
        undoStack.Push(Graph.ToJson());
        while (undoStack.Count > MaximumUndoSteps)
        {
            // A stack cannot drop its oldest entry: rebuild it without the bottom entry.
            var kept = undoStack.Take(MaximumUndoSteps).Reverse().ToList();
            undoStack.Clear();
            foreach (var snapshot in kept)
            {
                undoStack.Push(snapshot);
            }
        }
        redoStack.Clear();
        IsDirty = true;
    }

    public ProcessNode AddNode(ActivityDescriptorDto activity, int? x = null, int? y = null)
    {
        BeginChange();
        var node = new ProcessNode
        {
            Id = NextNodeId(),
            Type = activity.Type,
            Name = activity.DisplayName,
        };
        foreach (var setting in activity.Settings)
        {
            if (!string.IsNullOrEmpty(setting.DefaultValue))
            {
                node.Settings[setting.Name] = setting.DefaultValue;
            }
        }
        var position = FreePosition(x, y);
        node.X = position.X;
        node.Y = position.Y;
        Graph.Nodes.Add(node);
        SelectNode(node.Id);
        return node;
    }

    public void MoveNode(string nodeId, int x, int y)
    {
        var node = Graph.FindNode(nodeId);
        if (node is null)
        {
            return;
        }
        var newX = Math.Max(0, x);
        var newY = Math.Max(0, y);
        if (node.X == newX && node.Y == newY)
        {
            return;
        }
        BeginChange();
        node.X = newX;
        node.Y = newY;
    }

    public ProcessEdge? Connect(string fromNodeId, string toNodeId)
    {
        if (fromNodeId == toNodeId)
        {
            return null;
        }
        var from = Graph.FindNode(fromNodeId);
        var to = Graph.FindNode(toNodeId);
        if (from is null || to is null || ProcessGraph.IsTerminal(from.Type) || from.Type == ActivityTypes.GoBack || to.Type == ActivityTypes.Start)
        {
            return null;
        }
        if (Graph.Edges.Any(edge => edge.From == fromNodeId && edge.To == toNodeId && !edge.IsErrorPath))
        {
            return null;
        }
        BeginChange();
        var edge = new ProcessEdge
        {
            Id = NextEdgeId(),
            From = fromNodeId,
            To = toNodeId,
            Order = Graph.Outgoing(fromNodeId).Count + 1,
        };
        Graph.Edges.Add(edge);
        SelectEdge(edge.Id);
        return edge;
    }

    public void DeleteSelected()
    {
        if (SelectedNodeId is not null)
        {
            var node = Graph.FindNode(SelectedNodeId);
            if (node is null || node.Type == ActivityTypes.Start)
            {
                return;
            }
            BeginChange();
            Graph.Nodes.Remove(node);
            Graph.Edges.RemoveAll(edge => edge.From == node.Id || edge.To == node.Id);
            SelectedNodeId = null;
        }
        else if (SelectedEdgeId is not null)
        {
            BeginChange();
            Graph.Edges.RemoveAll(edge => edge.Id == SelectedEdgeId);
            SelectedEdgeId = null;
        }
    }

    public void Undo()
    {
        if (undoStack.Count == 0)
        {
            return;
        }
        redoStack.Push(Graph.ToJson());
        Graph = ProcessGraph.FromJson(undoStack.Pop());
        KeepSelectionIfStillThere();
        IsDirty = true;
    }

    public void Redo()
    {
        if (redoStack.Count == 0)
        {
            return;
        }
        undoStack.Push(Graph.ToJson());
        Graph = ProcessGraph.FromJson(redoStack.Pop());
        KeepSelectionIfStillThere();
        IsDirty = true;
    }

    /// <summary>Adds a copy of a step (new id, placed beside the original). Start steps cannot be copied.</summary>
    public ProcessNode? AddCopyOf(ProcessNode source)
    {
        if (source.Type == ActivityTypes.Start)
        {
            return null;
        }
        BeginChange();
        var copy = new ProcessNode
        {
            Id = NextNodeId(),
            Type = source.Type,
            Name = source.Name + " (copy)",
            X = source.X + 40,
            Y = source.Y + NodeHeight + 30,
            MaximumRetries = source.MaximumRetries,
            RetryDelaySeconds = source.RetryDelaySeconds,
        };
        foreach (var setting in source.Settings)
        {
            copy.Settings[setting.Key] = setting.Value;
        }
        Graph.Nodes.Add(copy);
        SelectNode(copy.Id);
        return copy;
    }

    /// <summary>Arranges the steps in columns by their distance from the start, left to right.</summary>
    public void AutoLayout()
    {
        BeginChange();
        var depthByNode = new Dictionary<string, int>(StringComparer.Ordinal);
        var queue = new Queue<string>();
        var start = Graph.Nodes.FirstOrDefault(node => node.Type == ActivityTypes.Start);
        if (start is not null)
        {
            depthByNode[start.Id] = 0;
            queue.Enqueue(start.Id);
        }
        while (queue.Count > 0)
        {
            var nodeId = queue.Dequeue();
            foreach (var edge in Graph.Outgoing(nodeId))
            {
                if (!depthByNode.ContainsKey(edge.To))
                {
                    depthByNode[edge.To] = depthByNode[nodeId] + 1;
                    queue.Enqueue(edge.To);
                }
            }
        }
        // Steps that cannot be reached from the start go in a last column.
        var lastDepth = depthByNode.Count == 0 ? 0 : depthByNode.Values.Max() + 1;
        foreach (var node in Graph.Nodes.Where(node => !depthByNode.ContainsKey(node.Id)))
        {
            depthByNode[node.Id] = lastDepth;
        }
        foreach (var column in Graph.Nodes.GroupBy(node => depthByNode[node.Id]))
        {
            var row = 0;
            foreach (var node in column.OrderBy(node => node.Y))
            {
                node.X = 60 + column.Key * (NodeWidth + 80);
                node.Y = 60 + row * (NodeHeight + 40);
                row++;
            }
        }
    }

    public IReadOnlyList<ProcessNode> FindNodes(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }
        return Graph.Nodes
            .Where(node => node.Name.Contains(text, StringComparison.OrdinalIgnoreCase)
                || node.Id.Contains(text, StringComparison.OrdinalIgnoreCase)
                || node.Type.Contains(text, StringComparison.OrdinalIgnoreCase)
                || node.Settings.Values.Any(value => value.Contains(text, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    public void SetDesignStatus(ProcessDesignStatus status)
    {
        BeginChange();
        Graph.DesignStatus = status;
    }

    /// <summary>Protects the design for one user, or removes the protection when userName is empty.</summary>
    public void SetProtection(string? userName)
    {
        BeginChange();
        Graph.ProtectedBy = string.IsNullOrWhiteSpace(userName) ? null : userName;
    }

    public void AddVariable()
    {
        BeginChange();
        var number = 1;
        while (Graph.Variables.Any(variable => variable.Name.Equals($"variable{number}", StringComparison.OrdinalIgnoreCase)))
        {
            number++;
        }
        Graph.Variables.Add(new ProcessVariableDefinition { Name = $"variable{number}" });
    }

    /// <summary>Declares a variable that a step already uses by name (a local text value); nothing happens when it exists.</summary>
    public void DeclareVariable(string name, ProcessVariableType type = ProcessVariableType.Text)
    {
        var trimmedName = (name ?? string.Empty).Trim();
        if (trimmedName.Length == 0 || Graph.Variables.Any(variable => variable.Name.Equals(trimmedName, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }
        BeginChange();
        Graph.Variables.Add(new ProcessVariableDefinition { Name = trimmedName, Type = type, Direction = ProcessVariableDirection.Local });
    }

    /// <summary>The names used in a step that look like variables but are not declared (a hint: they may also be system values such as process.instance).</summary>
    public IReadOnlyList<string> UndeclaredNames(string? expression)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            return [];
        }
        var declared = new HashSet<string>(Graph.Variables.Select(variable => variable.Name), StringComparer.OrdinalIgnoreCase);
        var keywords = new HashSet<string>(["and", "or", "not", "true", "false", "null"], StringComparer.OrdinalIgnoreCase);
        var withoutText = System.Text.RegularExpressions.Regex.Replace(expression, "\"[^\"]*\"|'[^']*'", " ");
        var names = new List<string>();
        foreach (System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(withoutText, @"(?<![\w.])([A-Za-z_][A-Za-z0-9_]*)(?![\w.(])"))
        {
            var name = match.Groups[1].Value;
            if (!declared.Contains(name) && !keywords.Contains(name) && !names.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                names.Add(name);
            }
        }
        return names;
    }

    public void RemoveVariable(ProcessVariableDefinition variable)
    {
        BeginChange();
        Graph.Variables.Remove(variable);
    }

    // ---- geometry -------------------------------------------------------------------------------

    /// <summary>The path of a connection: from the right side of the source to the left side of the target.</summary>
    public string EdgePath(ProcessEdge edge)
    {
        var from = Graph.FindNode(edge.From);
        var to = Graph.FindNode(edge.To);
        if (from is null || to is null)
        {
            return string.Empty;
        }
        return CurvePath(from.X, from.Y, to.X, to.Y);
    }

    public static string CurvePath(int fromX, int fromY, int toX, int toY)
    {
        var startX = fromX + NodeWidth;
        var startY = fromY + NodeHeight / 2;
        var endX = toX;
        var endY = toY + NodeHeight / 2;
        var reach = Math.Max(40, Math.Abs(endX - startX) / 2);
        return FormattableString.Invariant(
            $"M {startX} {startY} C {startX + reach} {startY}, {endX - reach} {endY}, {endX} {endY}");
    }

    /// <summary>The dashed return line of a go-back step to its target step (empty when it has no valid target).</summary>
    public string GoBackPath(ProcessNode goBackNode)
    {
        var target = goBackNode.Setting("targetStepId") is { } targetId ? Graph.FindNode(targetId) : null;
        if (target is null)
        {
            return string.Empty;
        }
        var startX = goBackNode.X + NodeWidth / 2;
        var startY = goBackNode.Y + NodeHeight;
        var endX = target.X + NodeWidth / 2;
        var endY = target.Y + NodeHeight;
        var dip = Math.Max(startY, endY) + 50;
        return FormattableString.Invariant(
            $"M {startX} {startY} C {startX} {dip}, {endX} {dip}, {endX} {endY}");
    }

    public (int X, int Y) EdgeMiddle(ProcessEdge edge)
    {
        var from = Graph.FindNode(edge.From);
        var to = Graph.FindNode(edge.To);
        if (from is null || to is null)
        {
            return (0, 0);
        }
        var startX = from.X + NodeWidth;
        var startY = from.Y + NodeHeight / 2;
        var endX = to.X;
        var endY = to.Y + NodeHeight / 2;
        return ((startX + endX) / 2, (startY + endY) / 2);
    }

    public (int Width, int Height) CanvasSize()
    {
        var width = Graph.Nodes.Count == 0 ? 0 : Graph.Nodes.Max(node => node.X) + NodeWidth;
        var height = Graph.Nodes.Count == 0 ? 0 : Graph.Nodes.Max(node => node.Y) + NodeHeight;
        return (Math.Max(1400, width + 300), Math.Max(800, height + 300));
    }

    // ---- helpers --------------------------------------------------------------------------------

    private string NextNodeId()
    {
        var number = Graph.Nodes.Count + 1;
        while (Graph.Nodes.Any(node => node.Id == $"n{number}"))
        {
            number++;
        }
        return $"n{number}";
    }

    private string NextEdgeId()
    {
        var number = Graph.Edges.Count + 1;
        while (Graph.Edges.Any(edge => edge.Id == $"e{number}"))
        {
            number++;
        }
        return $"e{number}";
    }

    private (int X, int Y) FreePosition(int? x, int? y)
    {
        if (x is not null && y is not null)
        {
            return (Math.Max(0, x.Value), Math.Max(0, y.Value));
        }
        // Next to the selected step, otherwise in the first free place of a grid.
        var anchor = SelectedNode;
        var candidateX = anchor is null ? 60 : anchor.X + NodeWidth + 60;
        var candidateY = anchor?.Y ?? 60;
        while (Graph.Nodes.Any(node => Math.Abs(node.X - candidateX) < NodeWidth && Math.Abs(node.Y - candidateY) < NodeHeight))
        {
            candidateY += NodeHeight + 30;
        }
        return (candidateX, candidateY);
    }

    private void KeepSelectionIfStillThere()
    {
        if (SelectedNodeId is not null && Graph.FindNode(SelectedNodeId) is null)
        {
            SelectedNodeId = null;
        }
        if (SelectedEdgeId is not null && Graph.Edges.All(edge => edge.Id != SelectedEdgeId))
        {
            SelectedEdgeId = null;
        }
    }
}
