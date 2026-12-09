using System;
using System.Collections.Generic;
using System.Net;

namespace E.Standard.Web.Services;

public class HttpServiceOptions
{
    public string DefaultClientName { get; set; } = "";
    public string DefaultProxyClientName { get; set; } = "";
    /// <summary>
    /// Clients used for hosts marked by <see cref="Abstractions.IUntrustedHostGuard"/>
    /// (e.g. user-added custom services). Must be registered without automatic redirects.
    /// </summary>
    public string UntrustedClientName { get; set; } = "untrusted";
    public string UntrustedProxyClientName { get; set; } = "untrusted-proxy";
    public bool UseProxy => !String.IsNullOrEmpty(DefaultProxyClientName);
    public string[]? IgnoreProxyServers { get; set; }
    public bool ForceHttps { get; set; }
    public WebProxy? WebProxyInstance { get; set; }

    public Dictionary<string, string>? UrlOutputRedirections { get; set; }
    public Dictionary<string, string>? UrlInputRedirections { get; set; }

    public string[]? Legacy_AlwaysDownloadFrom { get; set; }
}
