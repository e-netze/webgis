using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using E.Standard.Api.App.Configuration;
using E.Standard.Web.Abstractions;

using Microsoft.Extensions.Options;

namespace E.Standard.Api.App.Services;

/// <summary>
/// SSRF protection for user-added custom services: the url must be http/https, must not match the
/// host blacklist and its host must resolve to public addresses only (unless listed in
/// <see cref="CustomServicesOptions.AllowHosts"/>).
/// </summary>
/// <remarks>
/// The check is done before the service is created. Allowed hosts are then marked as untrusted
/// (<see cref="IUntrustedHostGuard"/>): <c>HttpService</c> sends all requests to these hosts with the
/// untrusted http clients, which validate every redirect hop and connect only to allowed ip addresses
/// (no DNS rebinding). Urls taken from their responses (e.g. image <c>href</c>) are checked via
/// <c>IHttpService.IsAllowedFollowUpUrlAsync</c>.
/// </remarks>
public class CustomServiceUrlValidator : IUntrustedHostGuard
{
    // the untrusted host list is never shrunk (that would lift the protection), so limit its size
    private const int MaxUntrustedHosts = 10000;

    private readonly CustomServicesOptions _options;
    private readonly ConcurrentDictionary<string, byte> _untrustedHosts = new();

    private readonly IServiceProvider _serviceProvider;

    public CustomServiceUrlValidator(IOptions<CustomServicesOptions> options, IServiceProvider serviceProvider = null)
    {
        _options = options.Value;
        _serviceProvider = serviceProvider;
    }

    public bool IsEnabled => _options.Allow && !_options.HostBlacklist.Contains("forbidden");

    async public Task<bool> IsAllowedUrlAsync(string url, CancellationToken cancellationToken = default)
    {
        return Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri)
            && await IsAllowedUriAsync(uri, cancellationToken)
            && TryMarkUntrusted(uri);
    }

    #region IUntrustedHostGuard

    public int MaxRedirects => Math.Max(0, _options.MaxRedirects);

    public bool IsUntrusted(Uri uri)
        => !String.IsNullOrEmpty(uri?.DnsSafeHost) && _untrustedHosts.ContainsKey(uri.DnsSafeHost.ToLowerInvariant());

    async public Task EnsureAllowedAsync(Uri uri, CancellationToken cancellationToken = default)
    {
        if (!await IsAllowedUriAsync(uri, cancellationToken))
        {
            throw new InvalidOperationException("Custom service: url is not allowed");
        }
    }

    async public Task<bool> TryAddFollowUpUrlAsync(Uri followUp, CancellationToken cancellationToken = default)
        => await IsAllowedUriAsync(followUp, cancellationToken) && TryMarkUntrusted(followUp);

    async public ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        string host = context.DnsEndPoint.Host.ToLowerInvariant();
        var addresses = await Dns.GetHostAddressesAsync(host, cancellationToken);

        if (!IsAllowedHost(host))
        {
            addresses = addresses.Where(a => !DynamicContentFetcher.IsNonPublicAddress(a)).ToArray();
        }

        if (addresses.Length == 0)
        {
            throw new InvalidOperationException("Custom service: host is not allowed");
        }

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    #endregion

    private bool TryMarkUntrusted(Uri uri)
    {
        string host = uri.DnsSafeHost.ToLowerInvariant();

        if (_untrustedHosts.ContainsKey(host))
        {
            return true;
        }

        // hosts of CMS configured services stay trusted (client certs, default credentials, internal redirects)
        if (IsConfiguredServiceHost(host))
        {
            return true;
        }

        // fail closed: an unmarked host would be requested without the untrusted client
        if (_untrustedHosts.Count >= MaxUntrustedHosts)
        {
            return false;
        }

        _untrustedHosts.TryAdd(host, 0);
        return true;
    }

    async private Task<bool> IsAllowedUriAsync(Uri uri, CancellationToken cancellationToken)
    {
        if (!IsEnabled
            || uri == null
            || !uri.IsAbsoluteUri
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || String.IsNullOrEmpty(uri.DnsSafeHost))
        {
            return false;
        }

        string host = uri.DnsSafeHost.ToLowerInvariant();

        foreach (var pattern in _options.HostBlacklist)
        {
            try
            {
                if (Regex.IsMatch(host, pattern, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1)))
                {
                    return false;
                }
            }
            catch (ArgumentException)
            {
                // invalid pattern => fail closed
                return false;
            }
        }

        if (IsAllowedHost(host))
        {
            return true;
        }

        IPAddress[] addresses;
        try
        {
            addresses = await Dns.GetHostAddressesAsync(host, cancellationToken);
        }
        catch
        {
            return false;
        }

        return addresses.Length > 0 && !addresses.Any(DynamicContentFetcher.IsNonPublicAddress);
    }

    private bool IsConfiguredServiceHost(string host)
    {
        try
        {
            // resolved lazily: CacheService depends (indirectly) on HttpService, which uses this guard
            var cache = _serviceProvider?.GetService(typeof(Cache.CacheService)) as Cache.CacheService;
            return cache?.IsConfiguredServiceHost(host) == true;
        }
        catch
        {
            return false;
        }
    }

    private bool IsAllowedHost(string host)
    {
        foreach (var allowed in _options.AllowHosts)
        {
            if (allowed == "*"
                || allowed == host
                || (allowed.StartsWith("*.") && host.EndsWith(allowed.Substring(1))))
            {
                return true;
            }
        }

        return false;
    }
}
