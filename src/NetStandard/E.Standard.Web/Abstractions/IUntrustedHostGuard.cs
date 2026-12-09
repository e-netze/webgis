using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace E.Standard.Web.Abstractions;

/// <summary>
/// SSRF guard for hosts that are not configured by an administrator (e.g. user-added custom services).
/// Requests to such hosts are sent by <see cref="Services.HttpService"/> with the untrusted clients
/// (no automatic redirects, every redirect hop validated, only allowed ip addresses on connect).
/// </summary>
public interface IUntrustedHostGuard
{
    bool IsUntrusted(Uri uri);

    /// <summary>
    /// Throws if the url must not be requested (scheme, blacklist, non-public addresses).
    /// </summary>
    Task EnsureAllowedAsync(Uri uri, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates a url taken from the response of an untrusted host (e.g. an <c>href</c>) and
    /// marks its host as untrusted, so the follow-up request is guarded too.
    /// </summary>
    Task<bool> TryAddFollowUpUrlAsync(Uri followUp, CancellationToken cancellationToken = default);

    /// <summary>
    /// <see cref="SocketsHttpHandler.ConnectCallback"/>: connects only to allowed ip addresses (prevents DNS rebinding).
    /// </summary>
    ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken);

    int MaxRedirects { get; }
}
