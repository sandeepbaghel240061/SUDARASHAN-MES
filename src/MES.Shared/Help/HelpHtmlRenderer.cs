using System.Net;
using System.Text;

namespace MES.Shared.Help;

/// <summary>
/// Turns help topics into HTML. All text from the catalog is HTML-encoded, so the output is safe to show with
/// MarkupString. <see cref="RenderPage"/> returns a complete stand-alone page, <see cref="RenderFragment"/> only the
/// content that goes inside a panel.
/// </summary>
public static class HelpHtmlRenderer
{
    public static string RenderFragment(HelpTopic topic)
    {
        var html = new StringBuilder();
        html.Append("<article class=\"mes-help\">");
        html.Append("<h2>").Append(Encode(topic.Title)).Append("</h2>");
        html.Append("<p class=\"purpose\">").Append(Encode(topic.Purpose)).Append("</p>");

        if (topic.Operations.Count > 0)
        {
            html.Append("<h3>What you can do here</h3>");
            foreach (var operation in topic.Operations)
            {
                html.Append("<section class=\"operation\"><h4>").Append(Encode(operation.Name)).Append("</h4><ol>");
                foreach (var step in operation.Steps)
                {
                    html.Append("<li>").Append(Encode(step)).Append("</li>");
                }
                html.Append("</ol></section>");
            }
        }

        if (topic.Fields.Count > 0)
        {
            html.Append("<h3>Fields explained</h3><table class=\"fields\"><thead><tr><th>Field</th><th>Meaning</th></tr></thead><tbody>");
            foreach (var field in topic.Fields)
            {
                html.Append("<tr><td><strong>").Append(Encode(field.Name)).Append("</strong></td><td>")
                    .Append(Encode(field.Meaning)).Append("</td></tr>");
            }
            html.Append("</tbody></table>");
        }

        if (!string.IsNullOrWhiteSpace(topic.DemoExample))
        {
            html.Append("<h3>Worked example with demo data</h3><div class=\"example\">")
                .Append(Encode(topic.DemoExample))
                .Append("</div><p class=\"note\">Demo records start with <code>")
                .Append(Encode(DemoDataSet.CodePrefix))
                .Append("</code>. They exist only when demo data is switched on (development or demo mode).</p>");
        }

        html.Append("</article>");
        return html.ToString();
    }

    public static string RenderPage(HelpTopic topic)
    {
        return WrapPage(topic.Title, RenderFragment(topic));
    }

    public static string RenderIndexPage(IEnumerable<HelpTopic> topics, IEnumerable<(string Title, string Address)>? guides = null)
    {
        var html = new StringBuilder("<h1>SUDARASHAN-MES help</h1>");
        if (guides is not null)
        {
            html.Append("<h2>Guides</h2><ul>");
            foreach (var guide in guides)
            {
                html.Append("<li><a href=\"").Append(Encode(guide.Address)).Append("\">").Append(Encode(guide.Title)).Append("</a></li>");
            }
            html.Append("</ul><h2>Help for each screen</h2>");
        }
        html.Append("<ul>");
        foreach (var topic in topics.OrderBy(topic => topic.Title, StringComparer.OrdinalIgnoreCase))
        {
            var route = topic.Routes[0];
            html.Append("<li><a href=\"/help/page?route=").Append(WebUtility.UrlEncode(route)).Append("\">")
                .Append(Encode(topic.Title)).Append("</a> <small>").Append(Encode(route)).Append("</small></li>");
        }
        html.Append("</ul>");
        return WrapPage("Help index", html.ToString());
    }

    public static string WrapPage(string title, string bodyHtml)
    {
        return "<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>"
            + Encode(title) + " - SUDARASHAN-MES help</title><style>" + StyleSheet + "</style></head><body>"
            + bodyHtml + "</body></html>";
    }

    public const string StyleSheet =
        "body{font-family:Segoe UI,Arial,sans-serif;max-width:860px;margin:24px auto;padding:0 16px;color:#1f2933}"
        + ".mes-help h2{margin-top:0}.mes-help .purpose{font-size:1.05em;color:#3e4c59}"
        + ".mes-help h3{border-bottom:1px solid #d9e2ec;padding-bottom:4px;margin-top:24px}"
        + ".mes-help .operation{margin:8px 0 12px}.mes-help h4{margin:8px 0 4px}"
        + ".mes-help table.fields{border-collapse:collapse;width:100%}"
        + ".mes-help table.fields td,.mes-help table.fields th{border:1px solid #d9e2ec;padding:6px 8px;text-align:left;vertical-align:top}"
        + ".mes-help .example{background:#eef6ff;border-left:4px solid #1e5aa8;padding:10px 12px;white-space:pre-line}"
        + ".mes-help .note{color:#7b8794;font-size:.9em}";

    private static string Encode(string text)
    {
        return WebUtility.HtmlEncode(text);
    }
}
