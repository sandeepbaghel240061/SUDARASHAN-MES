using System.Net;
using System.Text;

namespace MES.Shipping;

/// <summary>One line of an advance shipping notice (ASN): a handling unit with its content.</summary>
public sealed record AdvanceShippingNoticeLine(
    string PackUnitNumber,
    string Kind,
    string? ParentPackUnitNumber,
    string? MaterialCode,
    decimal Quantity,
    IReadOnlyList<string> SerialNumbers);

/// <summary>
/// The advance shipping notice for a shipment, in a neutral structure an ERP or customer system can read.
/// The integration module can send it through its outbox; this module only builds it.
/// </summary>
public sealed record AdvanceShippingNoticeDto(
    string ShipmentNumber,
    string Status,
    string? CustomerCode,
    string? Carrier,
    string? Reference,
    string? TrackingNumber,
    DateTimeOffset? ShippedAtUtc,
    int TotalUnits,
    IReadOnlyList<AdvanceShippingNoticeLine> Lines);

/// <summary>Builds the printable delivery note and the advance shipping notice from a shipment.</summary>
public static class ShipmentDocuments
{
    public static AdvanceShippingNoticeDto BuildNotice(ShipmentDto shipment)
    {
        var lines = new List<AdvanceShippingNoticeLine>();
        foreach (var topLevelUnit in shipment.PackUnits)
        {
            AddLines(topLevelUnit, parentNumber: null, lines);
        }
        return new AdvanceShippingNoticeDto(
            shipment.Number,
            shipment.Status.ToString(),
            shipment.CustomerCode,
            shipment.Carrier,
            shipment.Reference,
            shipment.TrackingNumber,
            shipment.ShippedAtUtc,
            shipment.TotalUnits,
            lines);
    }

    /// <summary>A self-contained HTML page that can be printed from the browser. Every value is HTML-encoded.</summary>
    public static string BuildDeliveryNoteHtml(ShipmentDto shipment)
    {
        var notice = BuildNotice(shipment);
        var html = new StringBuilder();
        html.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Delivery note ")
            .Append(Encode(shipment.Number))
            .Append("</title><style>body{font-family:Arial,sans-serif;margin:24px}table{border-collapse:collapse;width:100%}")
            .Append("th,td{border:1px solid #999;padding:4px 8px;text-align:left;vertical-align:top}th{background:#eee}</style></head><body>");
        html.Append("<h1>Delivery note ").Append(Encode(shipment.Number)).Append("</h1>");
        html.Append("<p>Customer: ").Append(Encode(shipment.CustomerCode)).Append("<br>Carrier: ").Append(Encode(shipment.Carrier))
            .Append("<br>Reference: ").Append(Encode(shipment.Reference)).Append("<br>Tracking number: ").Append(Encode(shipment.TrackingNumber))
            .Append("<br>Status: ").Append(Encode(shipment.Status.ToString()))
            .Append("<br>Shipped: ").Append(shipment.ShippedAtUtc is { } shippedAt ? Encode(shippedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm") + " UTC") : "not yet")
            .Append("</p>");
        html.Append("<table><thead><tr><th>Handling unit</th><th>Type</th><th>Inside</th><th>Material</th><th>Quantity</th><th>Serial numbers</th></tr></thead><tbody>");
        foreach (var line in notice.Lines)
        {
            html.Append("<tr><td>").Append(Encode(line.PackUnitNumber))
                .Append("</td><td>").Append(Encode(line.Kind))
                .Append("</td><td>").Append(Encode(line.ParentPackUnitNumber))
                .Append("</td><td>").Append(Encode(line.MaterialCode))
                .Append("</td><td>").Append(line.Quantity == 0 ? string.Empty : line.Quantity.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture))
                .Append("</td><td>").Append(Encode(string.Join(", ", line.SerialNumbers)))
                .Append("</td></tr>");
        }
        html.Append("</tbody></table><p>Total serial-numbered units: ").Append(shipment.TotalUnits).Append("</p></body></html>");
        return html.ToString();
    }

    private static void AddLines(PackUnitDto packUnit, string? parentNumber, List<AdvanceShippingNoticeLine> lines)
    {
        lines.Add(new AdvanceShippingNoticeLine(
            packUnit.Number,
            packUnit.Kind.ToString(),
            parentNumber,
            packUnit.MaterialCode,
            packUnit.Quantity,
            packUnit.SerialNumbers));
        foreach (var child in packUnit.Children)
        {
            AddLines(child, packUnit.Number, lines);
        }
    }

    private static string Encode(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);
}
