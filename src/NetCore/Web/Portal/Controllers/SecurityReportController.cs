#nullable enable

using System;
using System.Collections.Generic;

using E.Standard.Configuration.Services;
using E.Standard.Custom.Core.Abstractions;
using E.Standard.Platform;
using E.Standard.Security.App.Json;
using E.Standard.Security.Cryptography;
using E.Standard.Security.Cryptography.Abstractions;
using E.Standard.WebApp.Reflection;
using E.Standard.WebApp.Security;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Portal.Core.AppCode.Configuration;
using Portal.Core.AppCode.Mvc;
using Portal.Core.AppCode.Services;
using Portal.Core.AppCode.Services.Security;

namespace Portal.Core.Controllers;

/// <summary>
/// Provides the evaluated security rules of this portal (<see cref="PortalSecurityReportRules"/>) for the
/// security report page of the API. The portal has no report page itself (admin login is usually disabled
/// on internet installations).
/// </summary>
public class SecurityReportController : PortalBaseController
{
    private readonly ConfigurationService _config;
    private readonly ICryptoService _crypto;

    public SecurityReportController(ILogger<SecurityReportController> logger,
                                    ConfigurationService config,
                                    UrlHelperService urlHelper,
                                    ICryptoService crypto,
                                    IOptions<ApplicationSecurityConfig> appSecurityConfig,
                                    IEnumerable<ICustomPortalSecurityService>? customSecurity = null)
        : base(logger, urlHelper, appSecurityConfig, customSecurity, crypto)
    {
        _config = config;
        _crypto = crypto;
    }

    /// <summary>
    /// Fail-closed (secure endpoint credentials or bearer token required). The response is encrypted
    /// (<see cref="CryptoPurposes.SecurityReport"/>), so only instances with the same crypto keys can read it.
    /// </summary>
    [EndpointAuthorization(
        AuthorizationType = EndpointAuthorizationType.UrlPassword | EndpointAuthorizationType.Basic | EndpointAuthorizationType.BearerToken
        )]
    public IActionResult Data()
    {
        string? Read(string key) => _config[PortalConfigKeys.ToKey(key)];

        var loginEnabled = bool.TryParse(Read("allow-subscriber-login"), out var login) && login;

        var data = new SecurityReportData
        {
            InstanceType = "portal",
            InstanceName = _config[PortalConfigKeys.PortalName]?.Trim() ?? "",
            Version = WebGISVersion.Version.ToString(),
            CreatedUtc = DateTime.UtcNow,
            LoginEnabled = loginEnabled,
            Profile = SecurityProfileExtensions.ParseProfile(Read(SecurityProfileExtensions.ConfigKey)),
            Rows = SecurityReportEvaluator.Evaluate(PortalSecurityReportRules.Rules, Read, loginEnabled)
        };

        return Content(_crypto.EncryptAuthenticated(data.ToJson(), CryptoPurposes.SecurityReport), "text/plain");
    }
}
