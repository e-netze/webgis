using System.Text.Encodings.Web;
using System.Text.Json;

using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Portal.Core.AppCode.Extensions;

/// <summary>
/// Helpers to write server values into inline scripts/attributes as safe JavaScript literals.
/// Use instead of <c>'@Html.Raw(value)'</c>.
/// </summary>
static public class JsHtmlHelperExtensions
{
    private static readonly JsonSerializerOptions _options = new()
    {
        // default encoder escapes < > & ' " and non-ASCII => safe inside <script> and HTML attributes
        Encoder = JavaScriptEncoder.Default
    };

    /// <summary>Returns a quoted JS string literal or <c>null</c>.</summary>
    static public IHtmlContent JsString(this IHtmlHelper html, string value)
        => new HtmlString(value is null ? "null" : JsonSerializer.Serialize(value, _options));

    /// <summary>Returns the JS literal for a value.</summary>
    static public IHtmlContent JsJson(this IHtmlHelper html, object value)
        => new HtmlString(JsonSerializer.Serialize(value, _options));

    /// <summary>
    /// Makes an already serialized JSON string safe for inline scripts (no &lt;/script&gt; breakout).
    /// </summary>
    static public IHtmlContent JsRawJson(this IHtmlHelper html, string json)
        => new HtmlString(string.IsNullOrEmpty(json) ? "null" : json
            .Replace("<", "\\u003c")
            .Replace(">", "\\u003e")
            .Replace("&", "\\u0026")
            .Replace("\u2028", "\\u2028")
            .Replace("\u2029", "\\u2029"));
}
