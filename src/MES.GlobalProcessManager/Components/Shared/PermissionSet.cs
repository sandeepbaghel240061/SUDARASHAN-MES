namespace MES.GlobalProcessManager.Components.Shared;

/// <summary>The signed-in user's permissions, cascaded from the layout to hide actions the user cannot perform.
/// The application services still enforce every permission on the server.</summary>
public sealed class PermissionSet(IReadOnlySet<string> permissions)
{
    public static readonly PermissionSet Empty = new(new HashSet<string>());
    public bool Has(string permission) => permissions.Contains(permission);
    public bool Any(params string[] list) => list.Any(permissions.Contains);
}
