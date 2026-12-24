namespace MES.Production;

/// <summary>
/// Marks the current request as the inbound ERP flow. Only while it is active may an order be created as an ERP
/// order, and only then may the ERP-owned fields (planned start, due date, quantity) of an ERP order change.
/// The inbound order handler switches it on; the REST API of the order service never does.
/// </summary>
public sealed class ErpChangeContext
{
    public bool IsActive { get; set; }
}
