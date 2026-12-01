#nullable enable

using E.Standard.WebApp.Security;
using System;

namespace Api.Core.AppCode.Services.Security;

/// <summary>
/// Display helpers of the security report page. Texts are localized via the
/// <c>pages.security-report.*</c> keys (l10n/*/Pages.md); <c>t</c> resolves such a key suffix.
/// </summary>
public static class SecurityReportTexts
{
    public static readonly SecurityStatus[] Statuses =
    {
        SecurityStatus.Critical, SecurityStatus.Warning, SecurityStatus.Hint, SecurityStatus.Ok, SecurityStatus.NotApplicable
    };

    public static string Css(SecurityStatus s) => s.ToString().ToLower();

    public static string Icon(SecurityStatus s) => s switch
    {
        SecurityStatus.Ok => "✔",
        SecurityStatus.Warning => "▲",
        SecurityStatus.Critical => "✖",
        SecurityStatus.Hint => "ℹ",
        _ => "–"
    };

    public static string Status(SecurityStatus s, Func<string, string> t) => t(s switch
    {
        SecurityStatus.Ok => "status-ok",
        SecurityStatus.Warning => "status-warning",
        SecurityStatus.Critical => "status-critical",
        SecurityStatus.Hint => "status-hint",
        _ => "status-na"
    });

    public static string Category(SecurityCategory c, Func<string, string> t) => t(c switch
    {
        SecurityCategory.CompatibilityOptOut => "category-optout",
        SecurityCategory.FeatureEnablement => "category-feature",
        _ => "category-tuning"
    });

    public static string Risk(SecurityRisk r, Func<string, string> t) => t(r switch
    {
        SecurityRisk.High => "risk-high",
        SecurityRisk.Medium => "risk-medium",
        SecurityRisk.Low => "risk-low",
        _ => "risk-info"
    });

    public static string Group(SecurityGroup g, Func<string, string> t) => g switch
    {
        SecurityGroup.Authentication => t("group-authentication"),
        SecurityGroup.SessionsCookies => t("group-sessions-cookies"),
        SecurityGroup.PasswordPolicy => t("group-password-policy"),
        SecurityGroup.BruteForceProtection => t("group-brute-force"),
        SecurityGroup.AdminEndpoints => t("group-admin-endpoints"),
        SecurityGroup.TlsCsrf => t("group-tls-csrf"),
        SecurityGroup.EmbeddingHeaderAuth => t("group-embedding-header-auth"),
        SecurityGroup.ExternalContent => t("group-external-content"),
        SecurityGroup.DataQueries => t("group-data-queries"),
        SecurityGroup.ReverseProxy => t("group-reverse-proxy"),
        SecurityGroup.Legacy => t("group-legacy"),
        _ => g.ToString()
    };
}
