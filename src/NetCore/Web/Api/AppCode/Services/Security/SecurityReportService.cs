#nullable enable

using System;

using E.Standard.Configuration.Services;
using E.Standard.Platform;
using E.Standard.WebApp.Options;
using E.Standard.WebApp.Security;

using Microsoft.Extensions.Options;

namespace Api.Core.AppCode.Services.Security;

/// <summary>
/// Evaluates <see cref="SecurityReportRules"/> against the current api.config.
/// </summary>
public class SecurityReportService
{
    private readonly ConfigurationService _config;
    private readonly SecurityOptions _securityOptions;

    public SecurityReportService(ConfigurationService config, IOptions<SecurityOptions> securityOptions)
    {
        _config = config;
        _securityOptions = securityOptions.Value;
    }

    public bool HasEndpointCredentials
        => !String.IsNullOrEmpty(_securityOptions.EndpointAuthorizationUrlPassword)
           || (!String.IsNullOrEmpty(_securityOptions.EndpointAuthorizationBasicUsername)
               && !String.IsNullOrEmpty(_securityOptions.EndpointAuthorizationBasicPassword));

    public SecurityReport CreateReport()
    {
        string? Read(string key) => _config[$"Api:{key}"];

        var loginEnabled = bool.TryParse(Read("allow-subscriber-login"), out var login) && login;
        var rows = SecurityReportEvaluator.Evaluate(SecurityReportRules.Rules, Read, loginEnabled);

        return new SecurityReport
        {
            Api = new SecurityReportInstance
            {
                Title = "WebGIS API",
                ConfigFile = "api.config",
                Version = WebGISVersion.Version.ToString(),
                Rows = rows,
                Groups = SecurityReportEvaluator.BuildGroups(rows),
                LoginEnabled = loginEnabled,
                Profile = SecurityProfileExtensions.ParseProfile(Read(SecurityProfileExtensions.ConfigKey))
            },
            HasEndpointCredentials = HasEndpointCredentials
        };
    }
}
