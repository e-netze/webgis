#nullable enable

using System.Collections.Generic;

using E.Standard.WebApp.Security;

namespace Portal.Core.AppCode.Services.Security;

using static SecurityRuleChecks;
using static SecurityVerdict;

/// <summary>
/// Security-relevant portal.config keys, shown in the security report of the API (via securityreport/data).
/// Keep in sync with the Security annex of the admin documentation (annex/security.rst).
/// </summary>
public static class PortalSecurityReportRules
{
    private const string Login = "annex-security-subscriber-login";
    private const string Sessions = "annex-security-sessions";
    private const string Redirects = "annex-security-redirects";
    private const string Endpoints = "annex-security-endpoints";
    private const string Portal = "annex-security-portal";
    private const string Legacy = "annex-security-legacy";

    private const SecurityCategory CompatOptOut = SecurityCategory.CompatibilityOptOut;
    private const SecurityCategory Feature = SecurityCategory.FeatureEnablement;
    private const SecurityCategory Fine = SecurityCategory.FineTuning;

    public static IReadOnlyList<SecurityRule> Rules { get; } = new List<SecurityRule>
    {
        new("allow-subscriber-login", "false", Feature, SecurityGroup.Authentication, SecurityRisk.High, Login,
            c => V(!c.Bool("allow-subscriber-login", false)),
            c => Ok),
        new("allow-subscriber-user-access-page-settings", "false", Feature, SecurityGroup.Authentication, SecurityRisk.Medium, Portal,
            c => c.Bool("allow-subscriber-user-access-page-settings", false) ? Hint : Ok,
            c => c.Bool("allow-subscriber-user-access-page-settings", false) ? Hint : Ok,
            requiresLogin: true),
        new("security:allowed-redirect-hosts", "-", Fine, SecurityGroup.Authentication, SecurityRisk.Medium, Redirects,
            c => c.IsSet("security:allowed-redirect-hosts") ? Hint : Ok,
            c => c.IsSet("security:allowed-redirect-hosts") ? Hint : Ok),

        new("security:cookie-secure", "auto", Fine, SecurityGroup.SessionsCookies, SecurityRisk.Medium, Sessions,
            c => V(c.Is("security:cookie-secure", "auto", "auto", "always")),
            c => V(c.Is("security:cookie-secure", "auto", "auto", "always"))),
        new("security:accept-legacy-auth-cookie", "false", CompatOptOut, SecurityGroup.SessionsCookies, SecurityRisk.High, Sessions,
            c => V(!c.Bool("security:accept-legacy-auth-cookie", false)),
            c => V(!c.Bool("security:accept-legacy-auth-cookie", false))),

        new(EndpointUrlPassword, "-", Fine, SecurityGroup.AdminEndpoints, SecurityRisk.Medium, Endpoints,
            c => EndpointCredentials(c, true, EndpointUrlPassword),
            c => EndpointCredentials(c, false, EndpointUrlPassword), secret: true),
        new(EndpointBasicAuthUsername, "-", Fine, SecurityGroup.AdminEndpoints, SecurityRisk.Medium, Endpoints,
            c => EndpointCredentials(c, true, EndpointBasicAuthUsername),
            c => EndpointCredentials(c, false, EndpointBasicAuthUsername)),
        new(EndpointBasicAuthPassword, "-", Fine, SecurityGroup.AdminEndpoints, SecurityRisk.Medium, Endpoints,
            c => EndpointCredentials(c, true, EndpointBasicAuthPassword),
            c => EndpointCredentials(c, false, EndpointBasicAuthPassword), secret: true),

        // suppresses the X-Frame-Options header: the portal can be embedded in foreign pages (clickjacking)
        new("security_allow_iframe_embedding", "false", CompatOptOut, SecurityGroup.EmbeddingHeaderAuth, SecurityRisk.Medium, Portal,
            c => V(!c.Bool("security_allow_iframe_embedding", false)),
            c => c.Bool("security_allow_iframe_embedding", false) ? Hint : Ok),
        // the user (and roles) are taken from request headers: only safe behind a proxy that sets/overwrites these headers
        new("header-authentication:use", "false", Feature, SecurityGroup.EmbeddingHeaderAuth, SecurityRisk.High, Portal,
            c => V(!c.Bool("header-authentication:use", false)),
            c => c.Bool("header-authentication:use", false) ? Hint : Ok),

        // removed setting: ignored, but a leftover value contains a plain text password
        new("ImpersonateUser", "-", Fine, SecurityGroup.Legacy, SecurityRisk.Medium, Legacy,
            c => c.IsSet("ImpersonateUser") ? Deviation : NotApplicable,
            c => c.IsSet("ImpersonateUser") ? Deviation : NotApplicable, secret: true),
    };
}
