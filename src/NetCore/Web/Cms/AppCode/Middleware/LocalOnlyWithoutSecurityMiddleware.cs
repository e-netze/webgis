using System;
using System.Net;
using System.Threading.Tasks;

using E.Standard.Security.App.Json;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cms.AppCode.Middleware;

/// <summary>
/// Fail-closed protection: if no application-security.config is configured,
/// the CMS is only reachable directly from the local machine (no proxy headers).
/// </summary>
public class LocalOnlyWithoutSecurityMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IOptionsMonitor<ApplicationSecurityConfig> _applicationSecurity;

    public LocalOnlyWithoutSecurityMiddleware(
        RequestDelegate next,
        IOptionsMonitor<ApplicationSecurityConfig> applicationSecurity,
        ILogger<LocalOnlyWithoutSecurityMiddleware> logger)
    {
        _next = next;
        _applicationSecurity = applicationSecurity;

        if (_applicationSecurity.CurrentValue?.UseApplicationSecurity != true)
        {
            logger.LogWarning(
                "SECURITY: _config/application-security.config not found. " +
                "The CMS runs without authentication and is only accessible from localhost. " +
                "Create the file (users or identity provider) to enable remote access.");
        }
    }

    public async Task Invoke(HttpContext context)
    {
        if (_applicationSecurity.CurrentValue?.UseApplicationSecurity != true && !IsDirectLocalRequest(context))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "text/plain; charset=utf-8";
            await context.Response.WriteAsync(
                "Forbidden: CMS security is not configured (_config/application-security.config is missing). " +
                "Until it is configured, the CMS is only accessible from localhost.");
            return;
        }

        await _next.Invoke(context);
    }

    private static bool IsDirectLocalRequest(HttpContext context)
    {
        var headers = context.Request.Headers;
        if (headers.ContainsKey("X-Forwarded-For")
            || headers.ContainsKey("X-Forwarded-Host")
            || headers.ContainsKey("Forwarded")
            || headers.ContainsKey("X-Real-IP"))
        {
            return false;
        }

        var remoteIp = context.Connection.RemoteIpAddress;

        return remoteIp != null && IPAddress.IsLoopback(remoteIp.IsIPv4MappedToIPv6 ? remoteIp.MapToIPv4() : remoteIp);
    }
}
