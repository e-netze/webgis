using E.Standard.WebApp.Security;

namespace E.Standard.WebApp.Test.Security;

public class SecurityReportTests
{
    private static SecurityRule Rule(string key, SecurityGroup group, SecurityRisk risk, bool requiresLogin = false)
        => new(key, "false", SecurityCategory.FeatureEnablement, group, risk, "anchor",
               c => SecurityRuleChecks.V(!c.Bool(key, false)),
               c => SecurityVerdict.Ok,
               requiresLogin: requiresLogin);

    [Fact]
    public void Evaluate_RequiresLogin_IsNotApplicableWithoutLogin()
    {
        var rules = new[] { Rule("a", SecurityGroup.Authentication, SecurityRisk.High, requiresLogin: true) };

        var rows = SecurityReportEvaluator.Evaluate(rules, _ => "true", loginEnabled: false);

        Assert.Equal(SecurityStatus.NotApplicable, rows[0].Internet);
    }

    [Fact]
    public void BuildGroups_AggregatesHighestRiskAndWorstStatus()
    {
        var rules = new[]
        {
            Rule("a", SecurityGroup.SessionsCookies, SecurityRisk.Low),
            Rule("b", SecurityGroup.SessionsCookies, SecurityRisk.Medium),
            Rule("c", SecurityGroup.Authentication, SecurityRisk.High)
        };
        var values = new Dictionary<string, string> { ["b"] = "true" };

        var groups = SecurityReportEvaluator.BuildGroups(
            SecurityReportEvaluator.Evaluate(rules, k => values.GetValueOrDefault(k), loginEnabled: true));

        Assert.Equal(new[] { SecurityGroup.Authentication, SecurityGroup.SessionsCookies }, groups.Select(g => g.Group));

        var sessions = groups[1];
        Assert.Equal(SecurityRisk.Medium, sessions.Risk);
        Assert.Equal(SecurityStatus.Warning, sessions.Internet);
        Assert.Equal(SecurityStatus.Ok, sessions.Intranet);
        Assert.True(sessions.HasFindings);
        Assert.False(groups[0].HasFindings);
    }

    [Fact]
    public void SecurityReportData_JsonRoundtrip_KeepsRowsAndUsesEnumNames()
    {
        var data = new SecurityReportData
        {
            InstanceType = "portal",
            LoginEnabled = true,
            Rows = SecurityReportEvaluator.Evaluate(new[] { Rule("a", SecurityGroup.EmbeddingHeaderAuth, SecurityRisk.High) },
                                                    _ => "true", loginEnabled: true)
        };

        var json = data.ToJson();
        var result = SecurityReportData.FromJson(json)!;

        Assert.Contains("\"EmbeddingHeaderAuth\"", json);
        Assert.DoesNotContain("IsFinding", json);
        Assert.Equal("portal", result.InstanceType);
        Assert.True(result.LoginEnabled);
        var row = Assert.Single(result.Rows);
        Assert.Equal("a", row.Key);
        Assert.Equal("true", row.Value);
        Assert.Equal(SecurityGroup.EmbeddingHeaderAuth, row.Group);
        Assert.Equal(SecurityStatus.Critical, row.Internet);
        Assert.True(row.IsFinding);
    }
}
