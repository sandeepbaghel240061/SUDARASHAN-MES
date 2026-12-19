namespace MES.ProcessBuilder.Services;

/// <summary>Another person who has the same process open.</summary>
public sealed record CollaborationPeer(Guid SessionId, string UserName, string Color, string? SelectedNodeId);

public enum CollaborationMessageKind
{
    /// <summary>Someone opened or closed the process, or selected another step.</summary>
    Presence = 1,
    /// <summary>Someone changed the draft; the message carries the whole design.</summary>
    Graph = 2,
    /// <summary>Someone saved the draft; the message carries the new record version.</summary>
    Saved = 3,
}

public sealed record CollaborationMessage(
    string ProcessCode,
    int VersionNumber,
    Guid SenderId,
    CollaborationMessageKind Kind,
    string? GraphJson = null,
    Guid? DefinitionVersion = null);

/// <summary>
/// Lets several people edit the same process draft at the same time. It lives once in the builder application, so
/// everybody who uses this builder shares it: it knows who has which process open and which step they selected, and it
/// passes the changes of one person on to the others. The people merge the changes themselves (see GraphMerge).
/// </summary>
public sealed class CollaborationHub
{
    private static readonly string[] Colors = ["#e67e22", "#1abc9c", "#e84393", "#f1c40f", "#9b59b6", "#3498db", "#2ecc71", "#ff6b6b"];

    private readonly object gate = new();
    private readonly Dictionary<string, Dictionary<Guid, CollaborationPeer>> peersByProcess = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(string Code, int Version), string> unsavedDesigns = [];
    private int joinCounter;

    public event Action<CollaborationMessage>? MessageReceived;

    public void Join(string processCode, int versionNumber, Guid sessionId, string userName)
    {
        lock (gate)
        {
            if (!peersByProcess.TryGetValue(processCode, out var peers))
            {
                peers = [];
                peersByProcess[processCode] = peers;
            }
            peers[sessionId] = new CollaborationPeer(sessionId, userName, Colors[joinCounter++ % Colors.Length], null);
        }
        Raise(new CollaborationMessage(processCode, versionNumber, sessionId, CollaborationMessageKind.Presence));
    }

    public void Leave(string processCode, int versionNumber, Guid sessionId)
    {
        lock (gate)
        {
            if (peersByProcess.TryGetValue(processCode, out var peers))
            {
                peers.Remove(sessionId);
                if (peers.Count == 0)
                {
                    peersByProcess.Remove(processCode);
                    unsavedDesigns.Remove((processCode, versionNumber));
                }
            }
        }
        Raise(new CollaborationMessage(processCode, versionNumber, sessionId, CollaborationMessageKind.Presence));
    }

    public void Select(string processCode, int versionNumber, Guid sessionId, string? nodeId)
    {
        lock (gate)
        {
            if (peersByProcess.TryGetValue(processCode, out var peers) && peers.TryGetValue(sessionId, out var peer))
            {
                peers[sessionId] = peer with { SelectedNodeId = nodeId };
            }
        }
        Raise(new CollaborationMessage(processCode, versionNumber, sessionId, CollaborationMessageKind.Presence));
    }

    public IReadOnlyList<CollaborationPeer> OthersOn(string processCode, Guid sessionId)
    {
        lock (gate)
        {
            return peersByProcess.TryGetValue(processCode, out var peers)
                ? peers.Values.Where(peer => peer.SessionId != sessionId).ToList()
                : [];
        }
    }

    public void PublishGraph(string processCode, int versionNumber, Guid sessionId, string graphJson)
    {
        lock (gate)
        {
            unsavedDesigns[(processCode, versionNumber)] = graphJson;
        }
        Raise(new CollaborationMessage(processCode, versionNumber, sessionId, CollaborationMessageKind.Graph, graphJson));
    }

    public void PublishSaved(string processCode, int versionNumber, Guid sessionId, Guid definitionVersion)
    {
        lock (gate)
        {
            unsavedDesigns.Remove((processCode, versionNumber));
        }
        Raise(new CollaborationMessage(processCode, versionNumber, sessionId, CollaborationMessageKind.Saved, null, definitionVersion));
    }

    /// <summary>The newest design of a draft that someone changed but nobody has saved yet.</summary>
    public string? UnsavedDesign(string processCode, int versionNumber)
    {
        lock (gate)
        {
            return unsavedDesigns.GetValueOrDefault((processCode, versionNumber));
        }
    }

    private void Raise(CollaborationMessage message)
    {
        var handlers = MessageReceived?.GetInvocationList() ?? [];
        foreach (var handler in handlers)
        {
            try
            {
                ((Action<CollaborationMessage>)handler)(message);
            }
            catch (Exception exception) when (exception is ObjectDisposedException or InvalidOperationException)
            {
                // The person's browser tab is already gone; the others still get the message.
            }
        }
    }
}
