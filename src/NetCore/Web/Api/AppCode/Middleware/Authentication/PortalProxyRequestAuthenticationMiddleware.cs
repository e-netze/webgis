using System;
using System.Collections.Specialized;
using System.Threading.Tasks;

using Api.Core.AppCode.Extensions;
using Api.Core.AppCode.Services;

using E.Standard.Api.App.Extensions;
using E.Standard.CMS.Core;
using E.Standard.Custom.Core;
using E.Standard.Security.Cryptography;
using E.Standard.Security.Cryptography.Abstractions;
using E.Standard.WebApp.Abstraction;

using Microsoft.AspNetCore.Http;

namespace Api.Core.AppCode.Middleware.Authentication;

public class PortalProxyRequestAuthenticationMiddleware
{
    // portal and api run on synchronized servers, allow some clock skew
    private const long MaxTokenAgeSeconds = 300;

    private readonly RequestDelegate _next;

    public PortalProxyRequestAuthenticationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    async public Task Invoke(HttpContext httpContext,
                             IEndPointReflectionProvider endpointReflection,
                             ICryptoService crypto)
    {
        if (httpContext.User.ApplyAuthenticationMiddleware(endpointReflection, ApiAuthenticationTypes.PortalProxyRequest))
        {
            //
            // entsprichte dem früheren "allowEncryptedUiParameter" Parameter beim GetHMACUser();
            //

            NameValueCollection nvc = httpContext.Request.FormAndQueryParameters();

            // "unix-seconds|username|role1|role2..."
            if (!String.IsNullOrWhiteSpace(nvc["__ui"])
                && crypto.TryDecryptAuthenticated(nvc["__ui"], CryptoPurposes.PortalProxyToolUser, out var userInfo)
                && userInfo.Split('|') is var keyInfos
                && keyInfos.Length > 1
                && long.TryParse(keyInfos[0], out var unixSeconds)
                && Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - unixSeconds) <= MaxTokenAgeSeconds)
            {
                string username = keyInfos[1];
                string[] userroles = keyInfos.Length > 2 ? keyInfos[2..] : null;
                string task = nvc["__ft"];

                if (!String.IsNullOrWhiteSpace(username))
                {
                    var ui = new CmsDocument.UserIdentification(username, userroles, null, null, task: task);
                    httpContext.User = ui.ToClaimsPrincipal(ApiAuthenticationTypes.PortalProxyRequest);
                }
            }
        }

        await _next(httpContext);
    }
}
