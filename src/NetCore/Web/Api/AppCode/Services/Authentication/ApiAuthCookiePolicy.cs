using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

using E.Standard.Api.App.Extensions;
using E.Standard.Configuration.Services;
using E.Standard.Custom.Core.Abstractions;

using Microsoft.Extensions.Logging;

namespace Api.Core.AppCode.Services.Authentication;

/// <summary>
/// Decides once (at startup) whether the api auth cookie is needed:
/// subscriber login is allowed or a custom authentication service requires it.
/// If not, ApiCookieAuthenticationService ignores incoming cookies and does not set new ones.
/// </summary>
public class ApiAuthCookiePolicy
{
    private int _setCookieWarned;

    // not initialized (eg. tests) => previous behavior
    public bool IsEnabled { get; private set; } = true;

    public void Initialize(ConfigurationService config,
                           IEnumerable<ICustomApiAuthenticationMiddlewareService> customAuthenticationServices,
                           ILogger logger)
    {
        var reasons = new List<string>();

        if (config.AllowSubscriberLogin())
        {
            reasons.Add("allow-subscriber-login");
        }

        reasons.AddRange((customAuthenticationServices ?? [])
            .Where(s => s.ApiAuthCookieRequired)
            .Select(s => s.GetType().Name));

        IsEnabled = reasons.Count > 0;

        if (IsEnabled)
        {
            logger.LogInformation("Api auth cookie enabled: {Reasons}", String.Join(", ", reasons.Distinct()));
        }
        else
        {
            logger.LogInformation("Api auth cookie disabled: subscriber login is not allowed and no custom authentication requires it");
        }
    }

    internal bool ShouldWarnSetCookie() => Interlocked.Exchange(ref _setCookieWarned, 1) == 0;
}
