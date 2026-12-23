using MES.Application.Abstractions;
using MES.Domain.Inventory;
using MES.Domain.ProcessEngine;
using MES.Domain.ProcessEngine.Expressions;
using MES.Domain.Production;
using MES.Domain.Quality;
using MES.Notification;
using MES.Warehouse;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MES.ProcessEngine.Activities;

/// <summary>Checks that a product code exists.</summary>
internal sealed class ProductValidationActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.ProductValidation,
        "Product validation",
        ActivityCategories.Manufacturing,
        "Checks that a product exists. Outcome ok or nok.",
        "box",
        [new ActivitySettingInfo("productExpression", "Product code", ActivitySettingKind.Expression, true, "For example: scannedProduct")],
        ["ok", "nok"]);

    public async Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var productCode = ExpressionValues.AsText(context.EvaluateSetting("productExpression"));
        var dbContext = context.Services.GetRequiredService<IApplicationDbContext>();
        var lookup = await ScanLookup.ValidateAsync("product", productCode, dbContext, context.Now, cancellationToken);
        context.SetVariable("product.valid", lookup.IsValid);
        return ActivityResult.Next(lookup.IsValid ? "ok" : "nok", lookup.Message);
    }
}

/// <summary>Checks a production order: it exists and can be worked on.</summary>
internal sealed class WorkOrderValidationActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.WorkOrderValidation,
        "Work order validation",
        ActivityCategories.Manufacturing,
        "Checks that a production order exists and is released or in progress. Sets order.status, order.number and order.productId.",
        "clipboard",
        [new ActivitySettingInfo("orderExpression", "Order number", ActivitySettingKind.Expression, true, "For example: orderNumber")],
        ["ok", "nok"]);

    public async Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var orderNumber = ExpressionValues.AsText(context.EvaluateSetting("orderExpression"));
        var dbContext = context.Services.GetRequiredService<IApplicationDbContext>();
        var order = await dbContext.ProductionOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Number == orderNumber.ToUpper(), cancellationToken);
        if (order is null)
        {
            context.SetVariable("order.valid", false);
            return ActivityResult.Next("nok", $"Production order '{orderNumber}' does not exist.");
        }
        context.SetVariable("order.number", order.Number);
        context.SetVariable("order.status", order.Status.ToString());
        context.SetVariable("order.productId", order.ProductId);
        var isExecutable = order.Status is OrderStatus.Released or OrderStatus.InProgress;
        context.SetVariable("order.valid", isExecutable);
        return ActivityResult.Next(
            isExecutable ? "ok" : "nok",
            isExecutable ? $"Order {order.Number} is {order.Status}." : $"Order {order.Number} is {order.Status} and cannot be worked on.");
    }
}

/// <summary>Checks a material lot: it exists, belongs to the material, is released and not expired.</summary>
internal sealed class MaterialVerificationActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.MaterialVerification,
        "Material verification",
        ActivityCategories.Manufacturing,
        "Checks that a lot is of the expected material, released and not expired. Outcome ok or nok.",
        "check-circle",
        [
            new ActivitySettingInfo("materialExpression", "Material code", ActivitySettingKind.Expression, true, "For example: requiredMaterial"),
            new ActivitySettingInfo("lotExpression", "Lot number", ActivitySettingKind.Expression, true, "For example: scannedLot"),
        ],
        ["ok", "nok"]);

    public async Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var materialCode = ExpressionValues.AsText(context.EvaluateSetting("materialExpression")).ToUpperInvariant();
        var lotNumber = ExpressionValues.AsText(context.EvaluateSetting("lotExpression"));
        var dbContext = context.Services.GetRequiredService<IApplicationDbContext>();
        var material = await dbContext.Materials.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Code == materialCode, cancellationToken);
        var lot = await dbContext.MaterialLots.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.LotNumber == lotNumber, cancellationToken);
        string? problem = null;
        if (material is null)
        {
            problem = $"Material '{materialCode}' does not exist.";
        }
        else if (lot is null)
        {
            problem = $"Lot '{lotNumber}' does not exist.";
        }
        else if (lot.MaterialId != material.Id)
        {
            problem = $"Lot {lot.LotNumber} is not material {material.Code}.";
        }
        else if (!lot.IsUsable(DateOnly.FromDateTime(context.Now.UtcDateTime)))
        {
            problem = $"Lot {lot.LotNumber} cannot be used (status {lot.Status}, expires {lot.ExpiresOn:yyyy-MM-dd}).";
        }
        context.SetVariable("material.verified", problem is null);
        return ActivityResult.Next(problem is null ? "ok" : "nok", problem ?? $"Lot {lotNumber} of {materialCode} is usable.");
    }
}

/// <summary>Issues material from stock to a production order component.</summary>
internal sealed class MaterialConsumptionActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.MaterialConsumption,
        "Material consumption",
        ActivityCategories.Manufacturing,
        "Issues a quantity of a component from a storage location (a given lot, or the earliest expiry first) to a production order and records the consumption and the genealogy. Needs a signed-in user with the stock permission. Simulations do not post stock.",
        "package",
        [
            new ActivitySettingInfo("orderExpression", "Order number", ActivitySettingKind.Expression, true),
            new ActivitySettingInfo("materialExpression", "Component material code", ActivitySettingKind.Expression, true),
            new ActivitySettingInfo("quantityExpression", "Quantity (in the component's unit)", ActivitySettingKind.Expression, true),
            new ActivitySettingInfo("locationExpression", "Storage location code", ActivitySettingKind.Expression, true, "For example: \"LINE1-SIDE\""),
            new ActivitySettingInfo("lotExpression", "Lot number", ActivitySettingKind.Expression, false, "Empty: earliest expiry first"),
        ],
        ["ok", "nok"]);

    public async Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var orderNumber = ExpressionValues.AsText(context.EvaluateSetting("orderExpression")).ToUpperInvariant();
        var materialCode = ExpressionValues.AsText(context.EvaluateSetting("materialExpression")).ToUpperInvariant();
        var quantity = ExpressionValues.AsNumber(context.EvaluateSetting("quantityExpression"), "quantity");
        var locationCode = ExpressionValues.AsText(context.EvaluateSetting("locationExpression")).ToUpperInvariant();
        var lotNumber = context.EvaluateSetting("lotExpression") is { } lotValue ? ExpressionValues.AsText(lotValue) : null;
        if (context.IsSimulation)
        {
            return ActivityResult.Next("ok", $"simulation: would issue {quantity:0.###} of {materialCode} to {orderNumber} from {locationCode}");
        }
        var dbContext = context.Services.GetRequiredService<IApplicationDbContext>();
        var order = await dbContext.ProductionOrders.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Number == orderNumber, cancellationToken);
        if (order is null)
        {
            return ActivityResult.Next("nok", $"Production order '{orderNumber}' does not exist.");
        }
        var material = await dbContext.Materials.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Code == materialCode, cancellationToken);
        var component = material is null
            ? null
            : await dbContext.ProductionOrders
                .Where(candidate => candidate.Id == order.Id)
                .SelectMany(candidate => candidate.Components)
                .FirstOrDefaultAsync(candidate => candidate.MaterialId == material.Id, cancellationToken);
        if (component is null)
        {
            return ActivityResult.Next("nok", $"Order {orderNumber} has no component {materialCode}.");
        }
        var location = await dbContext.StorageLocations.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Code == locationCode, cancellationToken);
        if (location is null)
        {
            return ActivityResult.Next("nok", $"Storage location '{locationCode}' does not exist.");
        }
        Guid? lotId = null;
        if (lotNumber is not null)
        {
            var lot = await dbContext.MaterialLots.AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.LotNumber == lotNumber && candidate.MaterialId == material!.Id, cancellationToken);
            if (lot is null)
            {
                return ActivityResult.Next("nok", $"Lot '{lotNumber}' of {materialCode} does not exist.");
            }
            lotId = lot.Id;
        }
        var orderMaterialService = context.Services.GetRequiredService<IOrderMaterialService>();
        try
        {
            await orderMaterialService.IssueAsync(
                order.Id,
                new IssueRequest(component.Id, quantity, location.Id, lotId),
                cancellationToken);
        }
        catch (MES.Domain.Common.DomainException exception)
        {
            return ActivityResult.Next("nok", exception.Message);
        }
        catch (MES.Application.Common.ValidationFailedException exception)
        {
            return ActivityResult.Next("nok", exception.Message);
        }
        return ActivityResult.Next("ok", $"{quantity:0.###} of {materialCode} issued to {orderNumber}.");
    }
}

/// <summary>Records a quality check; a failed check can open a nonconformance.</summary>
internal sealed class QualityInspectionActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.QualityInspection,
        "Quality inspection",
        ActivityCategories.Manufacturing,
        "Judges a result with an expression (true = passed). A failed check ends with outcome 'fail' and can open a nonconformance (deviation) in the quality module. Simulations open nothing.",
        "search",
        [
            new ActivitySettingInfo("passExpression", "Passed when", ActivitySettingKind.Expression, true, "For example: torque >= 18.5 and torque <= 21.5"),
            new ActivitySettingInfo("title", "Deviation title", ActivitySettingKind.Template, false, "For example: Torque out of range on {{orderNumber}}"),
            new ActivitySettingInfo("severity", "Severity", ActivitySettingKind.Choice, false, null, ["Critical", "Major", "Minor"], "Major"),
            new ActivitySettingInfo("openNonconformance", "Open a nonconformance when failed", ActivitySettingKind.Boolean, false, null, null, "true"),
            new ActivitySettingInfo("orderExpression", "Order number", ActivitySettingKind.Expression, false, "Links the deviation to a production order"),
        ],
        ["pass", "fail"]);

    public async Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var passed = ExpressionValues.AsCondition(context.EvaluateSetting("passExpression"), "inspection");
        context.SetVariable("inspection.passed", passed);
        if (passed)
        {
            return ActivityResult.Next("pass", "inspection passed");
        }
        var message = "inspection failed";
        if (context.IsSettingTrue("openNonconformance", true) && !context.IsSimulation)
        {
            var reporter = context.Services.GetRequiredService<IDeviationReporter>();
            if (reporter.IsAvailable)
            {
                Guid? orderId = null;
                if (context.EvaluateSetting("orderExpression") is { } orderValue)
                {
                    var dbContext = context.Services.GetRequiredService<IApplicationDbContext>();
                    var orderNumber = ExpressionValues.AsText(orderValue).ToUpperInvariant();
                    orderId = await dbContext.ProductionOrders.AsNoTracking()
                        .Where(candidate => candidate.Number == orderNumber)
                        .Select(candidate => (Guid?)candidate.Id)
                        .FirstOrDefaultAsync(cancellationToken);
                }
                var severity = Enum.TryParse<DefectSeverity>(context.Setting("severity"), true, out var parsedSeverity)
                    ? parsedSeverity
                    : DefectSeverity.Major;
                var title = context.Setting("title") is { } titleTemplate ? context.Render(titleTemplate) : $"Failed inspection in process {context.InstanceNumber}";
                var number = await reporter.ReportAsync(
                    new DeviationReport(title, $"Process {context.ProcessCode} ({context.InstanceNumber}), step {context.Node.Name}.", severity, context.PlantId, null, null, orderId, null, null),
                    cancellationToken);
                if (number is not null)
                {
                    context.SetVariable("inspection.nonconformance", number);
                    message = $"inspection failed; nonconformance {number} opened";
                }
            }
        }
        return ActivityResult.Next("fail", message);
    }
}

/// <summary>Notifies the users of a role.</summary>
internal sealed class NotificationActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.Notification,
        "Notification",
        ActivityCategories.Notifications,
        "Sends an in-app notification (and optionally an e-mail) to the users of a role. Simulations send nothing.",
        "bell",
        [
            new ActivitySettingInfo("role", "Role", ActivitySettingKind.Role, true),
            new ActivitySettingInfo("title", "Title", ActivitySettingKind.Template, true),
            new ActivitySettingInfo("message", "Message", ActivitySettingKind.Template, true),
            new ActivitySettingInfo("severity", "Severity", ActivitySettingKind.Choice, false, null, ["Information", "Warning", "Critical"], "Information"),
            new ActivitySettingInfo("sendEmail", "Also send e-mail", ActivitySettingKind.Boolean, false, null, null, "false"),
        ],
        []);

    public async Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var roleName = context.RequiredSetting("role");
        var title = context.RenderSetting("title");
        if (context.IsSimulation)
        {
            return ActivityResult.Next(null, $"simulation: would notify {roleName}: {title}");
        }
        var notificationService = context.Services.GetRequiredService<INotificationService>();
        var severity = Enum.TryParse<MES.Domain.Notifications.NotificationSeverity>(context.Setting("severity"), true, out var parsedSeverity)
            ? parsedSeverity
            : MES.Domain.Notifications.NotificationSeverity.Information;
        var recipients = await notificationService.NotifyRoleAsync(
            new RoleNotification(
                roleName,
                title,
                context.RenderSetting("message"),
                severity,
                null,
                "ProcessInstance",
                context.InstanceId,
                context.IsSettingTrue("sendEmail")),
            cancellationToken);
        return ActivityResult.Next(null, $"{recipients} user(s) of {roleName} notified");
    }
}

/// <summary>Asks the business rules, with the process variables as facts.</summary>
internal sealed class RuleEvaluationActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.RuleEvaluation,
        "Rule evaluation",
        ActivityCategories.Notifications,
        "Evaluates the active business rules of the trigger point 'process.evaluate' over the process variables. Outcome 'passed', or 'blocked' when a blocking rule matches (rule.messages holds the reasons). Other rule actions are not carried out here.",
        "gavel",
        [],
        ["passed", "blocked"]);

    public async Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var gate = context.Services.GetRequiredService<IBusinessRuleGate>();
        var subject = new RuleSubject(
            RuleTriggerPoints.Process,
            context.PlantId,
            ExtraFacts: context.Variables.Values,
            EntityType: "ProcessInstance",
            EntityReference: context.InstanceNumber);
        var result = await gate.EvaluateAsync(subject, cancellationToken);
        var messages = string.Join(" ", result.Blocks.Select(block => block.Message));
        context.SetVariable("rule.messages", messages);
        return result.IsBlocked
            ? ActivityResult.Next("blocked", messages)
            : ActivityResult.Next("passed", result.Others.Count == 0 ? "no rule matched" : $"{result.Others.Count} non-blocking rule(s) matched");
    }
}
