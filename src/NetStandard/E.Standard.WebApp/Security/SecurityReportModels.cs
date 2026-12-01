using System.Text.Json.Serialization;

namespace E.Standard.WebApp.Security;

public enum SecurityCategory
{
    CompatibilityOptOut,
    FeatureEnablement,
    FineTuning
}

/// <summary>Logical group of the report. The order of the members is the display order.</summary>
public enum SecurityGroup
{
    Authentication,
    SessionsCookies,
    PasswordPolicy,
    BruteForceProtection,
    AdminEndpoints,
    TlsCsrf,
    EmbeddingHeaderAuth,
    ExternalContent,
    DataQueries,
    ReverseProxy,
    Legacy
}

public enum SecurityRisk
{
    High,
    Medium,
    Low,
    Info
}

/// <summary>Result of a rule evaluation as returned by a rule's evaluator.</summary>
public enum SecurityVerdict
{
    Ok,
    Deviation,
    /// <summary>Partly secured: always reported as warning, independent of the rule's risk.</summary>
    PartialDeviation,
    Hint,
    NotApplicable
}

/// <summary>Traffic light state shown in the report (per profile).</summary>
public enum SecurityStatus
{
    Ok,
    Warning,
    Critical,
    Hint,
    NotApplicable
}

/// <summary>Installation profile of an instance (<c>security:instance-profile</c>).</summary>
public enum SecurityProfile
{
    Internet,
    Intranet
}

public static class SecurityProfileExtensions
{
    public const string ConfigKey = "security:instance-profile";

    /// <summary>Parses the config value; <c>null</c> if not set or unknown (both profiles are shown).</summary>
    public static SecurityProfile? ParseProfile(string? value)
        => value?.Trim().ToLowerInvariant() switch
        {
            "internet" => SecurityProfile.Internet,
            "intranet" => SecurityProfile.Intranet,
            _ => null
        };

    /// <summary>Whether the internet (or intranet) evaluation is relevant for this profile (both, if no profile is set).</summary>
    public static bool Shows(this SecurityProfile? profile, bool internet)
        => profile == null || profile == (internet ? SecurityProfile.Internet : SecurityProfile.Intranet);
}

public class SecurityRuleContext
{
    private readonly Func<string, string?> _read;

    public SecurityRuleContext(Func<string, string?> read, bool loginEnabled)
    {
        _read = read;
        LoginEnabled = loginEnabled;
    }

    public bool LoginEnabled { get; }

    public string? Raw(string key)
    {
        var value = _read(key);
        return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public bool IsSet(string key) => Raw(key) != null;

    public string Str(string key, string defaultValue) => Raw(key) ?? defaultValue;

    public bool Bool(string key, bool defaultValue)
        => bool.TryParse(Raw(key), out var b) ? b : defaultValue;

    public long Int(string key, long defaultValue)
        => long.TryParse(Raw(key), out var l) ? l : defaultValue;

    public bool Is(string key, string defaultValue, params string[] values)
        => values.Contains(Str(key, defaultValue), StringComparer.OrdinalIgnoreCase);
}

public class SecurityRule
{
    public SecurityRule(string key,
                        string defaultValue,
                        SecurityCategory category,
                        SecurityGroup group,
                        SecurityRisk risk,
                        string annexAnchor,
                        Func<SecurityRuleContext, SecurityVerdict> internet,
                        Func<SecurityRuleContext, SecurityVerdict> intranet,
                        bool secret = false,
                        bool requiresLogin = false)
    {
        Key = key;
        DefaultValue = defaultValue;
        Category = category;
        Group = group;
        Risk = risk;
        AnnexAnchor = annexAnchor;
        Internet = internet;
        Intranet = intranet;
        Secret = secret;
        RequiresLogin = requiresLogin;
    }

    /// <summary>Key as written in api.config/portal.config (<c>section:key</c>), without the leading <c>Api:</c>/<c>Portal:</c>.</summary>
    public string Key { get; }
    public string DefaultValue { get; }
    public SecurityCategory Category { get; }
    public SecurityGroup Group { get; }
    public SecurityRisk Risk { get; }
    public string AnnexAnchor { get; }
    public bool Secret { get; }

    /// <summary>The rule only matters if allow-subscriber-login is enabled.</summary>
    public bool RequiresLogin { get; }

    public Func<SecurityRuleContext, SecurityVerdict> Internet { get; }
    public Func<SecurityRuleContext, SecurityVerdict> Intranet { get; }

    public SecurityStatus ToStatus(SecurityVerdict verdict, SecurityRuleContext context)
    {
        if (RequiresLogin && !context.LoginEnabled)
        {
            return SecurityStatus.NotApplicable;
        }

        return verdict switch
        {
            SecurityVerdict.Ok => SecurityStatus.Ok,
            SecurityVerdict.NotApplicable => SecurityStatus.NotApplicable,
            SecurityVerdict.Hint => SecurityStatus.Hint,
            SecurityVerdict.PartialDeviation => SecurityStatus.Warning,
            _ => Risk switch
            {
                SecurityRisk.High => SecurityStatus.Critical,
                SecurityRisk.Medium => SecurityStatus.Warning,
                _ => SecurityStatus.Hint
            }
        };
    }
}

/// <summary>Evaluated rule (plain data, so it can also be transferred from other instances).</summary>
public class SecurityReportRow
{
    public string Key { get; init; } = "";
    public string DefaultValue { get; init; } = "";
    public SecurityCategory Category { get; init; }
    public SecurityGroup Group { get; init; }
    public SecurityRisk Risk { get; init; }
    public string AnnexAnchor { get; init; } = "";
    public bool Secret { get; init; }

    public bool IsSet { get; init; }

    /// <summary>Display value; null for secrets (only shown as set / not set) and unset keys.</summary>
    public string? Value { get; init; }

    public SecurityStatus Internet { get; init; }
    public SecurityStatus Intranet { get; init; }

    [JsonIgnore]
    public bool IsFinding => IsFindingIn(null);

    /// <summary>Finding in the given profile (both profiles if <c>null</c>).</summary>
    public bool IsFindingIn(SecurityProfile? profile)
        => (profile.Shows(internet: true) && Internet is SecurityStatus.Critical or SecurityStatus.Warning)
           || (profile.Shows(internet: false) && Intranet is SecurityStatus.Critical or SecurityStatus.Warning);
}

public class SecurityReportGroup
{
    // Severity order used to aggregate the status of a group (the first one present wins).
    private static readonly SecurityStatus[] Severity =
    {
        SecurityStatus.Critical, SecurityStatus.Warning, SecurityStatus.Hint, SecurityStatus.Ok, SecurityStatus.NotApplicable
    };

    public SecurityReportGroup(SecurityGroup group, SecurityRisk risk, IReadOnlyList<SecurityReportRow> rows)
    {
        Group = group;
        Risk = risk;
        Rows = rows;
        Internet = Worst(rows.Select(r => r.Internet));
        Intranet = Worst(rows.Select(r => r.Intranet));
    }

    public SecurityGroup Group { get; }

    /// <summary>Static weight of the topic: the highest risk of its rules, unless overridden.</summary>
    public SecurityRisk Risk { get; }

    public IReadOnlyList<SecurityReportRow> Rows { get; }

    /// <summary>Worst status of the group's rows (internet profile).</summary>
    public SecurityStatus Internet { get; }

    /// <summary>Worst status of the group's rows (intranet profile).</summary>
    public SecurityStatus Intranet { get; }

    public bool HasFindings => Rows.Any(r => r.IsFinding);

    public bool HasFindingsIn(SecurityProfile? profile) => Rows.Any(r => r.IsFindingIn(profile));

    private static SecurityStatus Worst(IEnumerable<SecurityStatus> statuses)
    {
        var present = statuses.ToHashSet();
        return Severity.FirstOrDefault(present.Contains, SecurityStatus.NotApplicable);
    }
}
