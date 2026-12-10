using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

using E.Standard.Configuration.Services;
using E.Standard.Custom.Core.Abstractions;
using E.Standard.Security.App.Json;

using Microsoft.Extensions.Logging;

using Portal.Core.AppCode.Extensions;

namespace Portal.Core.AppCode.Services.Authentication;

/// <summary>
/// Decides once (at startup) whether any configured authentication method needs the portal auth cookie.
/// If not, WebgisCookieService ignores incoming cookies and does not set new ones.
/// </summary>
public class PortalAuthCookiePolicy
{
    private int _setCookieWarned;

    // not initialized (eg. tests) => previous behavior
    public bool IsEnabled { get; private set; } = true;

    public void Initialize(ConfigurationService config,
                           ApplicationSecurityConfig appSecurityConfig,
                           IEnumerable<ICustomPortalSecurityService> customSecurityServices,
                           IEnumerable<ICustomPortalAuthenticationMiddlewareService> customAuthenticationServices,
                           ILogger logger)
    {
        var allowedMethods = config.AllowedSecurityMethods().ToArray();
        var reasons = new List<string>();

        if (allowedMethods.Contains("windows"))
        {
            reasons.Add("security_allowed_methods: windows");
        }
        if (config.AllowSubscriberLogin())
        {
            reasons.Add("allow-subscriber-login");
        }
        if (appSecurityConfig?.OpenIdConnectConfiguration?.ExtendedRolesFrom == "windows")
        {
            reasons.Add("oidc extended-roles-from: windows");
        }

        reasons.AddRange((customSecurityServices ?? [])
            .Where(s => s.PortalAuthCookieRequired && allowedMethods.Contains(s.SecurityMethod?.ToLower()))
            .Select(s => s.GetType().Name));
        reasons.AddRange((customAuthenticationServices ?? [])
            .Where(s => s.PortalAuthCookieRequired)
            .Select(s => s.GetType().Name));

        IsEnabled = reasons.Count > 0;

        if (IsEnabled)
        {
            logger.LogInformation("Portal auth cookie enabled: {Reasons}", String.Join(", ", reasons.Distinct()));
        }
        else
        {
            logger.LogInformation("Portal auth cookie disabled: no cookie-based authentication method configured");
        }
    }

    internal bool ShouldWarnSetCookie() => Interlocked.Exchange(ref _setCookieWarned, 1) == 0;
}
