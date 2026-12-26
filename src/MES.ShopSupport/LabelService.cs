using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.ShopSupport;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.ShopSupport;

public interface ILabelService
{
    Task<PrinterDto> CreatePrinterAsync(CreatePrinterRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PrinterDto>> ListPrintersAsync(CancellationToken cancellationToken = default);
    Task<PrinterDto> DeactivatePrinterAsync(Guid printerId, CancellationToken cancellationToken = default);
    Task<TemplateDto> CreateTemplateAsync(CreateTemplateRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TemplateDto>> ListTemplatesAsync(CancellationToken cancellationToken = default);
    Task<TemplateDto> DeactivateTemplateAsync(Guid templateId, CancellationToken cancellationToken = default);
    Task<LabelPreviewDto> PreviewAsync(PrintLabelRequest request, CancellationToken cancellationToken = default);
    Task<PrintJobDto> PrintAsync(PrintLabelRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<PrintJobDto>> ListJobsAsync(PageRequest page, CancellationToken cancellationToken = default);
}

/// <summary>Sends finished label text to a printer. Replaceable, so tests need no printer.</summary>
public interface ILabelTransport
{
    Task SendAsync(string host, int port, string content, CancellationToken cancellationToken);
}

/// <summary>Raw printing: the text is written to the printer's TCP port (usually 9100).</summary>
internal sealed class TcpLabelTransport : ILabelTransport
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public async Task SendAsync(string host, int port, string content, CancellationToken cancellationToken)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(Timeout);
        using var client = new TcpClient();
        await client.ConnectAsync(host, port, timeoutSource.Token);
        await using var stream = client.GetStream();
        var bytes = Encoding.UTF8.GetBytes(content);
        await stream.WriteAsync(bytes, timeoutSource.Token);
        await stream.FlushAsync(timeoutSource.Token);
    }
}

/// <summary>
/// Label printing: templates with {{Field}} placeholders for lots, serial numbers, locations and handling units (or
/// free text), printers reached by raw TCP, and a log of every print job. The fields are filled from the master data,
/// so the label always shows what the system knows.
/// </summary>
internal sealed partial class LabelService(
    IApplicationDbContext db,
    ILabelTransport transport,
    IAccessGuard guard,
    IAuditTrail audit) : ILabelService
{
    [GeneratedRegex(@"\{\{\s*([A-Za-z0-9_.]+)\s*\}\}")]
    private static partial Regex FieldPattern();

    public async Task<PrinterDto> CreatePrinterAsync(CreatePrinterRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Labels.Manage, cancellationToken);
        var printer = new LabelPrinter(request.Code, request.Name, request.Language, request.Host, request.Port);
        if (await db.LabelPrinters.AnyAsync(existing => existing.Code == printer.Code, cancellationToken))
        {
            throw new ConflictException($"Printer {printer.Code} already exists.");
        }
        db.LabelPrinters.Add(printer);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(printer);
    }

    public async Task<IReadOnlyList<PrinterDto>> ListPrintersAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Labels.Read, cancellationToken);
        return (await db.LabelPrinters.AsNoTracking().OrderBy(printer => printer.Code).ToListAsync(cancellationToken)).Select(ToDto).ToList();
    }

    public async Task<PrinterDto> DeactivatePrinterAsync(Guid printerId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Labels.Manage, cancellationToken);
        var printer = await db.LabelPrinters.FirstOrDefaultAsync(existing => existing.Id == printerId, cancellationToken)
            ?? throw new NotFoundException(nameof(LabelPrinter), printerId);
        printer.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(printer);
    }

    public async Task<TemplateDto> CreateTemplateAsync(CreateTemplateRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Labels.Manage, cancellationToken);
        var template = new LabelTemplate(request.Code, request.Name, request.Subject, request.Language, request.Body);
        if (await db.LabelTemplates.AnyAsync(existing => existing.Code == template.Code, cancellationToken))
        {
            throw new ConflictException($"Template {template.Code} already exists.");
        }
        var unknownFields = FieldsOf(template.Body).Where(field => !IsKnownField(template.Subject, field)).ToList();
        if (unknownFields.Count > 0)
        {
            throw new ValidationFailedException("body", $"Unknown fields for a {template.Subject} label: {string.Join(", ", unknownFields)}. Known fields: {string.Join(", ", KnownFields(template.Subject))}.");
        }
        db.LabelTemplates.Add(template);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(template);
    }

    public async Task<IReadOnlyList<TemplateDto>> ListTemplatesAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Labels.Read, cancellationToken);
        return (await db.LabelTemplates.AsNoTracking().OrderBy(template => template.Code).ToListAsync(cancellationToken)).Select(ToDto).ToList();
    }

    public async Task<TemplateDto> DeactivateTemplateAsync(Guid templateId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Labels.Manage, cancellationToken);
        var template = await db.LabelTemplates.FirstOrDefaultAsync(existing => existing.Id == templateId, cancellationToken)
            ?? throw new NotFoundException(nameof(LabelTemplate), templateId);
        template.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(template);
    }

    public async Task<LabelPreviewDto> PreviewAsync(PrintLabelRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Labels.Read, cancellationToken);
        var template = await LoadTemplateAsync(request.TemplateCode, cancellationToken);
        var (content, missing) = await RenderAsync(template, request, cancellationToken);
        return new LabelPreviewDto(template.Code, content, missing);
    }

    public async Task<PrintJobDto> PrintAsync(PrintLabelRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Labels.Print, cancellationToken);
        var template = await LoadTemplateAsync(request.TemplateCode, cancellationToken);
        if (string.IsNullOrWhiteSpace(request.PrinterCode))
        {
            throw new ValidationFailedException("printerCode", "Choose a printer.");
        }
        var printerCode = Domain.Common.Guard.Code(request.PrinterCode, "Printer code");
        var printer = await db.LabelPrinters.FirstOrDefaultAsync(existing => existing.Code == printerCode && existing.IsActive, cancellationToken)
            ?? throw new ValidationFailedException("printerCode", $"Printer {printerCode} does not exist or is not in use.");
        if (printer.Language != template.Language)
        {
            throw new ValidationFailedException("printerCode", $"Printer {printer.Code} speaks {printer.Language}; the template is {template.Language}.");
        }
        var (content, missing) = await RenderAsync(template, request, cancellationToken);
        if (missing.Count > 0)
        {
            throw new ValidationFailedException("values", $"Values are missing for: {string.Join(", ", missing)}.");
        }

        var job = new LabelPrintJob(template.Id, printer.Id, request.SubjectKey ?? template.Code, content, request.Copies, guard.ActorName);
        if (printer.Host is not null && printer.Port is { } port)
        {
            try
            {
                var allCopies = string.Concat(Enumerable.Repeat(content + "\n", job.Copies));
                await transport.SendAsync(printer.Host, port, allCopies, cancellationToken);
                job.MarkSent();
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                job.MarkFailed($"Printer {printer.Code} not reached: {exception.Message}");
            }
        }
        db.LabelPrintJobs.Add(job);
        audit.Record(AuditAction.BusinessEvent, nameof(LabelPrintJob), job.Id.ToString(), $"Label {template.Code} for {job.SubjectKey} ({job.Copies}x) on {printer.Code}: {job.Status}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(job, template.Code, printer.Code);
    }

    public async Task<PagedResult<PrintJobDto>> ListJobsAsync(PageRequest page, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Labels.Read, cancellationToken);
        var jobs = db.LabelPrintJobs.AsNoTracking();
        var total = await jobs.CountAsync(cancellationToken);
        var pageOfJobs = await jobs.OrderByDescending(job => job.CreatedAtUtc).Skip(page.Skip).Take(page.SafePageSize).ToListAsync(cancellationToken);
        var templateCodes = await db.LabelTemplates.AsNoTracking().ToDictionaryAsync(template => template.Id, template => template.Code, cancellationToken);
        var printerCodes = await db.LabelPrinters.AsNoTracking().ToDictionaryAsync(printer => printer.Id, printer => printer.Code, cancellationToken);
        var dtos = pageOfJobs.Select(job => ToDto(job, templateCodes.GetValueOrDefault(job.TemplateId, "?"), printerCodes.GetValueOrDefault(job.PrinterId, "?"))).ToList();
        return new PagedResult<PrintJobDto>(dtos, total, page.SafePage, page.SafePageSize);
    }

    // ---- rendering ------------------------------------------------------------------------------

    internal static IReadOnlyList<string> FieldsOf(string body)
    {
        return FieldPattern().Matches(body).Select(match => match.Groups[1].Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    internal static IReadOnlyList<string> KnownFields(LabelSubject subject) => subject switch
    {
        LabelSubject.Lot => ["LotNumber", "MaterialCode", "MaterialName", "ExpiresOn", "Status", "SupplierLotNumber"],
        LabelSubject.SerialNumber => ["SerialNumber", "MaterialCode", "MaterialName", "LotNumber"],
        LabelSubject.StorageLocation => ["LocationCode", "LocationName"],
        LabelSubject.HandlingUnit => ["Number", "Kind"],
        _ => [],
    };

    private static bool IsKnownField(LabelSubject subject, string field)
    {
        // Free labels take any field name; every label may use Date and User.
        return subject == LabelSubject.Free
               || field.Equals("Date", StringComparison.OrdinalIgnoreCase)
               || field.Equals("User", StringComparison.OrdinalIgnoreCase)
               || KnownFields(subject).Contains(field, StringComparer.OrdinalIgnoreCase);
    }

    private async Task<(string Content, List<string> Missing)> RenderAsync(LabelTemplate template, PrintLabelRequest request, CancellationToken cancellationToken)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Date"] = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            ["User"] = guard.ActorName,
        };
        if (template.Subject != LabelSubject.Free)
        {
            if (string.IsNullOrWhiteSpace(request.SubjectKey))
            {
                throw new ValidationFailedException("subjectKey", $"Enter the {template.Subject} to print the label for.");
            }
            foreach (var pair in await LookUpAsync(template.Subject, request.SubjectKey.Trim(), cancellationToken))
            {
                values[pair.Key] = pair.Value;
            }
        }
        if (request.Values is not null)
        {
            foreach (var pair in request.Values)
            {
                values[pair.Key] = pair.Value;
            }
        }

        var missing = new List<string>();
        var content = FieldPattern().Replace(template.Body, match =>
        {
            var field = match.Groups[1].Value;
            if (values.TryGetValue(field, out var value))
            {
                return template.Language == LabelLanguage.Zpl ? EscapeZpl(value) : value;
            }
            missing.Add(field);
            return "";
        });
        return (content, missing.Distinct().ToList());
    }

    /// <summary>^ and ~ start commands in ZPL; a value must not be able to inject one.</summary>
    private static string EscapeZpl(string value) => value.Replace("^", " ").Replace("~", " ");

    private async Task<Dictionary<string, string>> LookUpAsync(LabelSubject subject, string key, CancellationToken cancellationToken)
    {
        var upper = key.ToUpperInvariant();
        switch (subject)
        {
            case LabelSubject.Lot:
            {
                var lot = await db.MaterialLots.AsNoTracking().FirstOrDefaultAsync(existing => existing.LotNumber == key || existing.LotNumber == upper, cancellationToken)
                    ?? throw new ValidationFailedException("subjectKey", $"Lot {key} not found.");
                var material = await db.Materials.AsNoTracking().FirstAsync(existing => existing.Id == lot.MaterialId, cancellationToken);
                return new Dictionary<string, string>
                {
                    ["LotNumber"] = lot.LotNumber,
                    ["MaterialCode"] = material.Code,
                    ["MaterialName"] = material.Name,
                    ["ExpiresOn"] = lot.ExpiresOn?.ToString("yyyy-MM-dd") ?? "",
                    ["Status"] = lot.Status.ToString(),
                    ["SupplierLotNumber"] = lot.SupplierLotNumber ?? "",
                };
            }
            case LabelSubject.SerialNumber:
            {
                var serial = await db.SerialUnits.AsNoTracking().FirstOrDefaultAsync(existing => existing.SerialNumber == key || existing.SerialNumber == upper, cancellationToken)
                    ?? throw new ValidationFailedException("subjectKey", $"Serial number {key} not found.");
                var material = await db.Materials.AsNoTracking().FirstAsync(existing => existing.Id == serial.MaterialId, cancellationToken);
                var lotNumber = serial.LotId is { } lotId
                    ? await db.MaterialLots.AsNoTracking().Where(existing => existing.Id == lotId).Select(existing => existing.LotNumber).FirstOrDefaultAsync(cancellationToken)
                    : null;
                return new Dictionary<string, string>
                {
                    ["SerialNumber"] = serial.SerialNumber,
                    ["MaterialCode"] = material.Code,
                    ["MaterialName"] = material.Name,
                    ["LotNumber"] = lotNumber ?? "",
                };
            }
            case LabelSubject.StorageLocation:
            {
                var location = await db.StorageLocations.AsNoTracking().FirstOrDefaultAsync(existing => existing.Code == upper, cancellationToken)
                    ?? throw new ValidationFailedException("subjectKey", $"Storage location {key} not found.");
                return new Dictionary<string, string> { ["LocationCode"] = location.Code, ["LocationName"] = location.Name };
            }
            case LabelSubject.HandlingUnit:
            {
                var unit = await db.PackUnits.AsNoTracking().FirstOrDefaultAsync(existing => existing.Number == key || existing.Number == upper, cancellationToken)
                    ?? throw new ValidationFailedException("subjectKey", $"Handling unit {key} not found.");
                return new Dictionary<string, string> { ["Number"] = unit.Number, ["Kind"] = unit.Kind.ToString() };
            }
            default:
                return [];
        }
    }

    private async Task<LabelTemplate> LoadTemplateAsync(string templateCode, CancellationToken cancellationToken)
    {
        var code = Domain.Common.Guard.Code(templateCode, "Template code");
        return await db.LabelTemplates.AsNoTracking().FirstOrDefaultAsync(existing => existing.Code == code && existing.IsActive, cancellationToken)
            ?? throw new ValidationFailedException("templateCode", $"Template {code} does not exist or is not in use.");
    }

    private static PrinterDto ToDto(LabelPrinter printer) => new(printer.Id, printer.Code, printer.Name, printer.Language, printer.Host, printer.Port, printer.IsActive);

    private static TemplateDto ToDto(LabelTemplate template) => new(template.Id, template.Code, template.Name, template.Subject, template.Language, template.Body, FieldsOf(template.Body), template.IsActive);

    private static PrintJobDto ToDto(LabelPrintJob job, string templateCode, string printerCode)
        => new(job.Id, templateCode, printerCode, job.SubjectKey, job.Copies, job.Status, job.Error, job.RequestedBy, job.CreatedAtUtc, job.Content);
}
