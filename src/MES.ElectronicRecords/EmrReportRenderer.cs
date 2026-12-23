using System.Net;
using System.Text;
using MES.Domain.ElectronicRecords;

namespace MES.ElectronicRecords;

/// <summary>Turns a report into a self-contained HTML page for preview and print. Every value is HTML-encoded.</summary>
internal static class EmrReportRenderer
{
    public static string ToHtml(EmrReportDto report)
    {
        var page = new StringBuilder();
        page.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>")
            .Append(Encode(report.Summary.Number)).Append("</title>")
            .Append("<style>")
            .Append("body{font-family:Segoe UI,Arial,sans-serif;font-size:13px;margin:24px;color:#222}")
            .Append("h1{font-size:20px;margin:0 0 4px}h2{font-size:15px;margin:18px 0 6px;border-bottom:1px solid #999}")
            .Append("table{border-collapse:collapse;margin:4px 0 8px}td,th{border:1px solid #bbb;padding:3px 8px;text-align:left}")
            .Append(".unsigned{background:#fde2e2}.signed{background:#e3f4e3}.cancelled{color:#888;text-decoration:line-through}")
            .Append(".meta{color:#555}")
            .Append("</style></head><body>");

        page.Append("<h1>").Append(Encode(report.Summary.DefinitionName)).Append(" · ").Append(Encode(report.Summary.Number)).Append("</h1>");
        page.Append("<div class=\"meta\">Key: ").Append(Encode(report.Summary.KeyText))
            .Append(" · Status: ").Append(report.Summary.Status)
            .Append(" · Opened by ").Append(Encode(report.Summary.OpenedBy))
            .Append(" at ").Append(report.Summary.OpenedAtUtc.ToString("u")).Append("</div>");
        if (!string.IsNullOrWhiteSpace(report.Description))
        {
            page.Append("<div class=\"meta\">").Append(Encode(report.Description)).Append("</div>");
        }
        if (report.Summary.RetainUntilUtc is { } retainUntil)
        {
            page.Append("<div class=\"meta\">Keep until ").Append(retainUntil.ToString("u")).Append("</div>");
        }

        foreach (var record in report.Records.OrderBy(record => record.BreakdownCode, BreakdownCodeComparer.Instance))
        {
            var cancelledClass = record.Status == EmrRecordStatus.Cancelled ? " class=\"cancelled\"" : "";
            page.Append("<h2").Append(cancelledClass).Append('>')
                .Append(Encode(record.BreakdownCode)).Append("  ").Append(Encode(record.Name))
                .Append(record.IsException ? " (exception)" : "")
                .Append(record.Status == EmrRecordStatus.Cancelled ? " (cancelled)" : "")
                .Append("</h2>");
            page.Append("<table><tr><th>Field</th><th>Value</th></tr>");
            foreach (var field in record.Fields)
            {
                page.Append("<tr><td>").Append(Encode(field.FieldName)).Append("</td><td>")
                    .Append(Encode(field.Value ?? ""))
                    .Append(field.CorrectionCount > 0 ? $" <i>(corrected {field.CorrectionCount}×)</i>" : "")
                    .Append("</td></tr>");
            }
            page.Append("</table>");

            var visibleSignatures = record.Signatures.Where(signature => signature.Status != EmrSignatureStatus.Cancelled).ToList();
            if (visibleSignatures.Count > 0)
            {
                page.Append("<table><tr><th>Signature</th><th>Role</th><th>Signed by</th><th>At</th><th>Comment</th></tr>");
                foreach (var signature in visibleSignatures)
                {
                    var rowClass = signature.Status == EmrSignatureStatus.Signed ? "signed" : "unsigned";
                    page.Append("<tr class=\"").Append(rowClass).Append("\"><td>")
                        .Append(Encode(signature.SignatureClass)).Append("</td><td>").Append(Encode(signature.RoleName)).Append("</td><td>")
                        .Append(signature.Status == EmrSignatureStatus.Signed ? Encode(signature.SignerUserName ?? "") : "<b>not signed</b>")
                        .Append("</td><td>").Append(signature.SignedAtUtc?.ToString("u") ?? "")
                        .Append("</td><td>").Append(Encode(signature.Comment ?? signature.Reason ?? ""))
                        .Append(signature.IsIntact ? "" : " <b>SIGNATURE DOES NOT MATCH</b>")
                        .Append("</td></tr>");
                }
                page.Append("</table>");
            }
        }

        if (report.Annotations.Count > 0)
        {
            page.Append("<h2>Annotations</h2><table><tr><th>When</th><th>Who</th><th>What</th></tr>");
            foreach (var annotation in report.Annotations.OrderBy(annotation => annotation.CreatedAtUtc))
            {
                page.Append("<tr><td>").Append(annotation.CreatedAtUtc.ToString("u")).Append("</td><td>")
                    .Append(Encode(annotation.CreatedBy)).Append("</td><td>").Append(Encode(annotation.Text)).Append("</td></tr>");
            }
            page.Append("</table>");
        }

        page.Append("</body></html>");
        return page.ToString();
    }

    private static string Encode(string text)
    {
        return WebUtility.HtmlEncode(text);
    }
}
