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

    [Theory]
    [InlineData("Internet", SecurityProfile.Internet)]
    [InlineData(" intranet ", SecurityProfile.Intranet)]
    [InlineData("dmz", null)]
    [InlineData(null, null)]
    public void ParseProfile_UnknownOrEmpty_IsNull(string? value, SecurityProfile? expected)
        => Assert.Equal(expected, SecurityProfileExtensions.ParseProfile(value));

    [Fact]
    public void IsFindingIn_OnlyConsidersTheProfile()
    {
        var row = new SecurityReportRow { Internet = SecurityStatus.Critical, Intranet = SecurityStatus.Ok };

        Assert.True(row.IsFindingIn(null));
        Assert.True(row.IsFindingIn(SecurityProfile.Internet));
        Assert.False(row.IsFindingIn(SecurityProfile.Intranet));
    }

    [Fact]
    public void RemoteInstance_ParseList_OptionalNameAndTrailingSlash()
    {
        var list = SecurityReportRemoteInstance.ParseList(" Staging|https://staging.example.com/api/ , https://prod.example.com/portal,, |");

        Assert.Equal(new[]
        {
            new SecurityReportRemoteInstance("Staging", "https://staging.example.com/api"),
            new SecurityReportRemoteInstance(null, "https://prod.example.com/portal")
        }, list);
    }

    [Fact]
    public void SecurityReportData_JsonRoundtrip_KeepsRowsAndUsesEnumNames()
    {
        var data = new SecurityReportData
        {
            InstanceType = "portal",
            LoginEnabled = true,
            Profile = SecurityProfile.Intranet,
            Rows = SecurityReportEvaluator.Evaluate(new[] { Rule("a", SecurityGroup.EmbeddingHeaderAuth, SecurityRisk.High) },
                                                    _ => "true", loginEnabled: true)
        };

        var json = data.ToJson();
        var result = SecurityReportData.FromJson(json)!;

        Assert.Contains("\"EmbeddingHeaderAuth\"", json);
        Assert.DoesNotContain("IsFinding", json);
        Assert.Equal("portal", result.InstanceType);
        Assert.True(result.LoginEnabled);
        Assert.Equal(SecurityProfile.Intranet, result.Profile);
        var row = Assert.Single(result.Rows);
        Assert.Equal("a", row.Key);
        Assert.Equal("true", row.Value);
        Assert.Equal(SecurityGroup.EmbeddingHeaderAuth, row.Group);
        Assert.Equal(SecurityStatus.Critical, row.Internet);
        Assert.True(row.IsFinding);
    }
}
