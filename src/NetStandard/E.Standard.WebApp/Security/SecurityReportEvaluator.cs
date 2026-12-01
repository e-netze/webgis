namespace E.Standard.WebApp.Security;

/// <summary>
/// Evaluates a rule catalog (api.config, portal.config, ...) against a configuration and builds the report groups.
/// </summary>
public static class SecurityReportEvaluator
{
    // Overrides the static group risk (default: highest risk of the group's rules).
    private static readonly Dictionary<SecurityGroup, SecurityRisk> GroupRiskOverrides = new();

    /// <param name="rules">Rule catalog of the instance.</param>
    /// <param name="read">Reads a key (as defined in the rules) from the instance configuration.</param>
    /// <param name="loginEnabled">Subscriber login enabled (rules with <c>RequiresLogin</c> are not applicable otherwise).</param>
    public static IReadOnlyList<SecurityReportRow> Evaluate(IEnumerable<SecurityRule> rules,
                                                            Func<string, string?> read,
                                                            bool loginEnabled)
    {
        var context = new SecurityRuleContext(read, loginEnabled);

        return rules.Select(rule =>
        {
            var isSet = context.IsSet(rule.Key);

            return new SecurityReportRow
            {
                Key = rule.Key,
                DefaultValue = rule.DefaultValue,
                Category = rule.Category,
                Group = rule.Group,
                Risk = rule.Risk,
                AnnexAnchor = rule.AnnexAnchor,
                Secret = rule.Secret,
                IsSet = isSet,
                Value = isSet && !rule.Secret ? context.Raw(rule.Key) : null,
                Internet = rule.ToStatus(rule.Internet(context), context),
                Intranet = rule.ToStatus(rule.Intranet(context), context)
            };
        }).ToArray();
    }

    /// <summary>Groups the rows in display order (order of <see cref="SecurityGroup"/>).</summary>
    public static IReadOnlyList<SecurityReportGroup> BuildGroups(IEnumerable<SecurityReportRow> rows)
        => rows
            .GroupBy(r => r.Group)
            .OrderBy(g => g.Key)
            .Select(g => new SecurityReportGroup(g.Key, GroupRisk(g.Key, g.Select(r => r.Risk)), g.ToArray()))
            .ToArray();

    public static SecurityRisk GroupRisk(SecurityGroup group, IEnumerable<SecurityRisk> ruleRisks)
        => GroupRiskOverrides.TryGetValue(group, out var risk)
            ? risk
            : ruleRisks.DefaultIfEmpty(SecurityRisk.Info).Min();  // High (= 0) is the highest risk
}

/// <summary>Checks shared by the rule catalogs of the different instances.</summary>
public static class SecurityRuleChecks
{
    public const string EndpointUrlPassword = "security:secure-endpoint-url-password";
    public const string EndpointBasicAuthUsername = "security:secure-endpoint-basicauth-username";
    public const string EndpointBasicAuthPassword = "security:secure-endpoint-basicauth-password";

    public static SecurityVerdict V(bool ok) => ok ? SecurityVerdict.Ok : SecurityVerdict.Deviation;

    public static SecurityVerdict InRange(SecurityRuleContext c, string key, long def, long min, long max)
    {
        var v = c.Int(key, def);
        return V(v >= min && v <= max);
    }

    /// <summary>Secure endpoint credentials: internet => deviation, intranet => hint when missing.</summary>
    public static SecurityVerdict EndpointCredentials(SecurityRuleContext c, bool internet, string key)
    {
        var urlPassword = c.IsSet(EndpointUrlPassword);
        var user = c.IsSet(EndpointBasicAuthUsername);
        var password = c.IsSet(EndpointBasicAuthPassword);

        // username without password (or vice versa) is an incomplete configuration
        if (user != password && key != EndpointUrlPassword)
        {
            return SecurityVerdict.Deviation;
        }

        if (urlPassword || (user && password))
        {
            return SecurityVerdict.Ok;
        }

        return internet ? SecurityVerdict.Deviation : SecurityVerdict.Hint;
    }
}
