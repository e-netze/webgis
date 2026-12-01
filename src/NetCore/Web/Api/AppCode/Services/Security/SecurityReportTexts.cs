#nullable enable

using E.Standard.WebApp.Security;

namespace Api.Core.AppCode.Services.Security;

/// <summary>Display texts/icons of the security report page (German, like the rest of the page).</summary>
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

    public static string Status(SecurityStatus s) => s switch
    {
        SecurityStatus.Ok => "OK",
        SecurityStatus.Warning => "Abweichung (mittel)",
        SecurityStatus.Critical => "Abweichung (hoch)",
        SecurityStatus.Hint => "Hinweis",
        _ => "Nicht relevant"
    };

    public static string Category(SecurityCategory c) => c switch
    {
        SecurityCategory.CompatibilityOptOut => "Kompatibilitäts-Opt-out",
        SecurityCategory.FeatureEnablement => "Feature-Freischaltung",
        _ => "Feinjustierung"
    };

    public static string Risk(SecurityRisk r) => r switch
    {
        SecurityRisk.High => "Hoch",
        SecurityRisk.Medium => "Mittel",
        SecurityRisk.Low => "Niedrig",
        _ => "Info"
    };

    public static string Group(SecurityGroup g) => g switch
    {
        SecurityGroup.Authentication => "Anmeldung & Registrierung",
        SecurityGroup.SessionsCookies => "Sitzungen & Cookies",
        SecurityGroup.PasswordPolicy => "Passwort-Richtlinie",
        SecurityGroup.BruteForceProtection => "Brute-Force-Schutz (Captcha/Lockout)",
        SecurityGroup.AdminEndpoints => "Admin-Endpoints",
        SecurityGroup.TlsCsrf => "TLS & CSRF",
        SecurityGroup.EmbeddingHeaderAuth => "Einbettung & Header-Auth",
        SecurityGroup.ExternalContent => "Externe Inhalte",
        SecurityGroup.DataQueries => "Daten & Abfragen",
        SecurityGroup.ReverseProxy => "Reverse Proxy",
        SecurityGroup.Legacy => "Altlasten",
        _ => g.ToString()
    };
}
