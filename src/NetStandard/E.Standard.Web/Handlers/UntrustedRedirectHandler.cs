using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using E.Standard.Web.Abstractions;

namespace E.Standard.Web.Handlers;

/// <summary>
/// Follows redirects manually and validates every hop with the <see cref="IUntrustedHostGuard"/>.
/// The primary handler must have <c>AllowAutoRedirect = false</c>.
/// </summary>
public class UntrustedRedirectHandler : DelegatingHandler
{
    private readonly IUntrustedHostGuard _guard;

    public UntrustedRedirectHandler(IUntrustedHostGuard guard)
    {
        _guard = guard;
    }

    async protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var current = request;

        for (int redirects = 0; ; redirects++)
        {
            // also needed with a proxy: then the connect callback only sees the proxy
            await _guard.EnsureAllowedAsync(current.RequestUri!, cancellationToken);

            var response = await base.SendAsync(current, cancellationToken);

            int status = (int)response.StatusCode;
            if (status < 300 || status >= 400 || response.Headers.Location == null)
            {
                return response;
            }

            if (redirects >= _guard.MaxRedirects)
            {
                response.Dispose();
                throw new HttpRequestException("Untrusted host: too many redirects");
            }

            var location = new Uri(current.RequestUri!, response.Headers.Location);
            bool keepMethod = response.StatusCode == HttpStatusCode.TemporaryRedirect
                           || response.StatusCode == HttpStatusCode.PermanentRedirect;
            response.Dispose();

            var next = new HttpRequestMessage(keepMethod ? current.Method : HttpMethod.Get, location);
            if (keepMethod)
            {
                next.Content = current.Content;
            }

            bool sameHost = String.Equals(location.Host, current.RequestUri!.Host, StringComparison.OrdinalIgnoreCase);
            foreach (var header in current.Headers)
            {
                if (!sameHost && header.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                next.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            current = next;
        }
    }
}
