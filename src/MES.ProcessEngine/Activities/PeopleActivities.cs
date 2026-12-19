using MES.Application.Abstractions;
using MES.Domain.Inventory;
using MES.Domain.ProcessEngine;
using MES.Domain.ProcessEngine.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MES.ProcessEngine.Activities;

/// <summary>Result of looking up a scanned or entered value in the master data.</summary>
internal sealed record LookupResult(bool IsValid, string Message, IReadOnlyDictionary<string, object?> Values);

/// <summary>Looks up scanned codes (material, lot, operator badge, product, order) in the live database.</summary>
internal static class ScanLookup
{
    public static readonly IReadOnlyList<string> Kinds = ["none", "material", "lot", "operator", "product", "order"];

    public static async Task<LookupResult> ValidateAsync(
        string kind,
        string value,
        IApplicationDbContext dbContext,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var none = new Dictionary<string, object?>();
        switch (kind.ToLowerInvariant())
        {
            case "material":
            {
                var material = await dbContext.Materials.AsNoTracking()
                    .FirstOrDefaultAsync(candidate => candidate.Code == value.ToUpper(), cancellationToken);
                return material is null
                    ? new LookupResult(false, $"Material '{value}' does not exist.", none)
                    : new LookupResult(true, $"Material {material.Code}.", new Dictionary<string, object?> { ["id"] = material.Id });
            }
            case "lot":
            {
                var lot = await dbContext.MaterialLots.AsNoTracking()
                    .FirstOrDefaultAsync(candidate => candidate.LotNumber == value, cancellationToken);
                if (lot is null)
                {
                    return new LookupResult(false, $"Lot '{value}' does not exist.", none);
                }
                var today = DateOnly.FromDateTime(now.UtcDateTime);
                var values = new Dictionary<string, object?>
                {
                    ["id"] = lot.Id,
                    ["status"] = lot.Status.ToString(),
                    ["materialId"] = lot.MaterialId,
                    ["isExpired"] = lot.ExpiresOn is { } expiresOn && expiresOn < today,
                };
                return lot.IsUsable(today)
                    ? new LookupResult(true, $"Lot {lot.LotNumber} is released.", values)
                    : new LookupResult(false, $"Lot {lot.LotNumber} cannot be used (status {lot.Status}).", values);
            }
            case "operator":
            {
                var badge = value.Trim();
                var operatorRecord = await dbContext.Operators.AsNoTracking()
                    .FirstOrDefaultAsync(
                        candidate => candidate.BadgeId == badge || candidate.EmployeeNumber == badge,
                        cancellationToken);
                if (operatorRecord is null || !operatorRecord.IsActive)
                {
                    return new LookupResult(false, "The badge does not belong to an active operator.", none);
                }
                return new LookupResult(
                    true,
                    $"Operator {operatorRecord.FullName}.",
                    new Dictionary<string, object?>
                    {
                        ["id"] = operatorRecord.Id,
                        ["name"] = operatorRecord.FullName,
                        ["employeeNumber"] = operatorRecord.EmployeeNumber,
                    });
            }
            case "product":
            {
                var product = await dbContext.Products.AsNoTracking()
                    .FirstOrDefaultAsync(candidate => candidate.Code == value.ToUpper(), cancellationToken);
                return product is null
                    ? new LookupResult(false, $"Product '{value}' does not exist.", none)
                    : new LookupResult(true, $"Product {product.Code}.", new Dictionary<string, object?> { ["id"] = product.Id });
            }
            case "order":
            {
                var order = await dbContext.ProductionOrders.AsNoTracking()
                    .FirstOrDefaultAsync(candidate => candidate.Number == value.ToUpper(), cancellationToken);
                return order is null
                    ? new LookupResult(false, $"Production order '{value}' does not exist.", none)
                    : new LookupResult(
                        true,
                        $"Order {order.Number} ({order.Status}).",
                        new Dictionary<string, object?>
                        {
                            ["id"] = order.Id,
                            ["status"] = order.Status.ToString(),
                            ["productId"] = order.ProductId,
                        });
            }
            default:
                return new LookupResult(true, "Accepted.", none);
        }
    }
}

/// <summary>A person approves or rejects.</summary>
internal sealed class ApprovalActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.Approval,
        "Approval",
        ActivityCategories.People,
        "A person with the role approves or rejects. The person who started the process can be barred from approving it.",
        "check",
        [
            new ActivitySettingInfo("title", "Title", ActivitySettingKind.Template, true, "For example: Approve line clearance for {{orderNumber}}"),
            new ActivitySettingInfo("instructions", "Instructions", ActivitySettingKind.Template),
            new ActivitySettingInfo("role", "Role", ActivitySettingKind.Role, true),
            new ActivitySettingInfo("dueHours", "Due after (hours)", ActivitySettingKind.Number),
            new ActivitySettingInfo("escalationRole", "Escalate to role", ActivitySettingKind.Role, false, "Notified when the task is overdue"),
            new ActivitySettingInfo("escalateAfterHours", "Escalate after (hours)", ActivitySettingKind.Number),
            new ActivitySettingInfo("allowStarter", "Starter may approve", ActivitySettingKind.Boolean, false, "Off (default): the person who started the process cannot approve", DefaultValue: "false"),
        ],
        ["approved", "rejected"]);

    public Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        return Task.FromResult(WaitForPerson(context, ProcessTaskKind.Approval, context.RenderSetting("title"), null, null, false));
    }

    internal static ActivityResult WaitForPerson(
        ActivityContext context,
        ProcessTaskKind kind,
        string title,
        string? inputVariable,
        string? inputPattern,
        bool checkAfterwards,
        bool? starterMayNotComplete = null)
    {
        var dueHours = context.NumberSetting("dueHours");
        var escalateAfterHours = context.NumberSetting("escalateAfterHours");
        var task = new ProcessTaskData(
            kind,
            title,
            context.RenderSetting("instructions"),
            context.Setting("role"),
            inputVariable,
            inputPattern,
            dueHours is { } due ? context.Now.AddHours((double)due) : null,
            escalateAfterHours is { } escalate ? context.Now.AddHours((double)escalate) : null,
            context.Setting("escalationRole"),
            null,
            null,
            null,
            starterMayNotComplete ?? !context.IsSettingTrue("allowStarter"));
        var message = $"waiting for {context.Setting("role")}: {title}";
        return checkAfterwards ? ActivityResult.WaitForThenCheck(task, message) : ActivityResult.WaitFor(task, message);
    }
}

/// <summary>An operator performs work and confirms it.</summary>
internal sealed class OperationActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.Operation,
        "Operation",
        ActivityCategories.Manufacturing,
        "A manual operation the operator performs and confirms (approved = done, rejected = could not be done, with a reason).",
        "wrench",
        [
            new ActivitySettingInfo("title", "Operation", ActivitySettingKind.Template, true, "For example: Fit and tighten cylinder head bolts"),
            new ActivitySettingInfo("instructions", "Work instruction", ActivitySettingKind.Template),
            new ActivitySettingInfo("role", "Role", ActivitySettingKind.Role, true, DefaultValue: "Operator"),
            new ActivitySettingInfo("dueHours", "Due after (hours)", ActivitySettingKind.Number),
            new ActivitySettingInfo("escalationRole", "Escalate to role", ActivitySettingKind.Role),
            new ActivitySettingInfo("escalateAfterHours", "Escalate after (hours)", ActivitySettingKind.Number),
        ],
        ["approved", "rejected"]);

    public Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        // The person doing the work may be the person who started the process, so there is no segregation here.
        var result = ApprovalActivity.WaitForPerson(
            context,
            ProcessTaskKind.Approval,
            context.RenderSetting("title"),
            null,
            null,
            false,
            starterMayNotComplete: false);
        return Task.FromResult(result);
    }
}

/// <summary>A person types a value.</summary>
internal sealed class UserInputActivity : ScanActivityBase
{
    public UserInputActivity()
        : base(ActivityTypes.UserInput, "User input", "edit", "A person enters a value, which is stored in a variable.", false)
    {
    }
}

internal sealed class BarcodeScanActivity : ScanActivityBase
{
    public BarcodeScanActivity()
        : base(ActivityTypes.BarcodeScan, "Barcode scan", "barcode", "An operator scans a barcode.", true)
    {
    }
}

internal sealed class QrScanActivity : ScanActivityBase
{
    public QrScanActivity()
        : base(ActivityTypes.QrScan, "QR scan", "qrcode", "An operator scans a QR code.", true)
    {
    }
}

internal sealed class RfidScanActivity : ScanActivityBase
{
    public RfidScanActivity()
        : base(ActivityTypes.RfidScan, "RFID scan", "wifi", "An operator reads an RFID tag.", true)
    {
    }
}

/// <summary>An operator identifies with a badge or employee number.</summary>
internal sealed class OperatorAuthenticationActivity : ScanActivityBase
{
    public OperatorAuthenticationActivity()
        : base(
            ActivityTypes.OperatorAuthentication,
            "Operator authentication",
            "user",
            "An operator scans a badge; it must belong to an active operator. operator.id and operator.name are set.",
            true,
            "operator")
    {
    }
}

/// <summary>
/// Waits for a value entered or scanned by a person, then optionally checks it against the master data
/// (material, lot, operator badge, product, order). Outcomes: ok / nok. The value is stored in the variable;
/// "{variable}.valid" tells whether the check passed.
/// </summary>
internal abstract class ScanActivityBase : IProcessActivity
{
    private readonly string fixedLookupKind;

    protected ScanActivityBase(string type, string displayName, string icon, string description, bool isScan, string lookupKind = "")
    {
        fixedLookupKind = lookupKind;
        var settings = new List<ActivitySettingInfo>
        {
            new("title", "Prompt", ActivitySettingKind.Template, true, "For example: Scan the lot of {{materialCode}}"),
            new("instructions", "Instructions", ActivitySettingKind.Template),
            new("role", "Role", ActivitySettingKind.Role, true, DefaultValue: "Operator"),
            new("variable", "Store in variable", ActivitySettingKind.Variable, true),
            new("pattern", "Required format (regular expression)", ActivitySettingKind.Text, false, "For example: LOT-[0-9]{6}"),
        };
        if (lookupKind.Length == 0)
        {
            settings.Add(new ActivitySettingInfo(
                "validateAs",
                "Check against",
                ActivitySettingKind.Choice,
                false,
                isScan ? "Look the value up in the master data" : null,
                ScanLookup.Kinds,
                "none"));
        }
        settings.Add(new ActivitySettingInfo("dueHours", "Due after (hours)", ActivitySettingKind.Number));
        settings.Add(new ActivitySettingInfo("escalationRole", "Escalate to role", ActivitySettingKind.Role));
        settings.Add(new ActivitySettingInfo("escalateAfterHours", "Escalate after (hours)", ActivitySettingKind.Number));
        Descriptor = new ActivityDescriptor(type, displayName, ActivityCategories.People, description, icon, settings, ["ok", "nok"]);
    }

    public ActivityDescriptor Descriptor { get; }

    public async Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var variableName = context.RequiredSetting("variable");
        if (!context.IsResumed)
        {
            if (context.IsSimulation && context.SimulatedValue() is { } simulatedValue)
            {
                return await CheckValueAsync(context, variableName, simulatedValue, cancellationToken);
            }
            return ApprovalActivity.WaitForPerson(
                context,
                ProcessTaskKind.Input,
                context.RenderSetting("title"),
                variableName,
                context.Setting("pattern"),
                true);
        }
        return await CheckValueAsync(context, variableName, context.ResumeValue ?? string.Empty, cancellationToken);
    }

    private async Task<ActivityResult> CheckValueAsync(
        ActivityContext context,
        string variableName,
        string value,
        CancellationToken cancellationToken)
    {
        context.SetVariable(variableName, value);
        var lookupKind = fixedLookupKind.Length > 0 ? fixedLookupKind : context.Setting("validateAs") ?? "none";
        if (lookupKind == "none")
        {
            context.SetVariable($"{variableName}.valid", true);
            return ActivityResult.Next("ok", $"{variableName} = {value}");
        }
        var dbContext = context.Services.GetRequiredService<IApplicationDbContext>();
        var lookup = await ScanLookup.ValidateAsync(lookupKind, value, dbContext, context.Now, cancellationToken);
        context.SetVariable($"{variableName}.valid", lookup.IsValid);
        foreach (var (name, lookedUpValue) in lookup.Values)
        {
            var prefix = lookupKind == "operator" ? "operator" : variableName;
            context.SetVariable($"{prefix}.{name}", lookedUpValue);
        }
        return ActivityResult.Next(lookup.IsValid ? "ok" : "nok", lookup.Message);
    }
}
