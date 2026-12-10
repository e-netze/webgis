using System;

namespace E.Standard.Security.Core.Extensions;

static public class UrlExtensions
{
    static public bool IsHttpOrHttps(this Uri uri)
        => uri != null
        && uri.IsAbsoluteUri
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    /// <summary>
    /// true, if the string is an absolute http(s) url
    /// </summary>
    static public bool IsHttpUrl(this string url)
        => url != null
        && Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.IsHttpOrHttps();

    static public bool IsHttpUrlOrContainsBacks(this string url)
        => url != null && (url.IsHttpUrl() || url.Contains("../"));

    /// <summary>
    /// Returns the url, if it is an absolute http(s) or a relative url (no javascript:, data:, ...), otherwise null.
    /// The result still needs to be encoded for the output context (e.g. HtmlEncode for attributes).
    /// </summary>
    static public string ToSafeHttpOrRelativeUrl(this string url)
    {
        if (String.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        url = url.Trim();

        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && !url.StartsWith("/"))
        {
            return uri.IsHttpOrHttps() ? url : null;
        }

        return url.Contains(':') ? null : url;
    }
}
