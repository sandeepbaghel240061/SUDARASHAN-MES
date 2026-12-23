using MES.Domain.ReasonCodes;

namespace MES.ReasonCodes;

/// <summary>Which module asks for the reason in a context (used to show the catalog across modules).</summary>
public static class ReasonContextInfo
{
    public static string ModuleOf(ReasonContext context) => ReasonContextModules.ModuleOf(context);
}
