#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

using E.Standard.WebApp.Security;

namespace Api.Core.AppCode.Services.Security;

/// <summary>Report section of one instance (this API, the portal, ...).</summary>
public class SecurityReportInstance
{
    public string Title { get; init; } = "";

    /// <summary>Configuration file the keys belong to, e.g. <c>api.config</c>.</summary>
    public string ConfigFile { get; init; } = "";

    public string? Version { get; init; }

    /// <summary>Base URL the report was read from; <c>null</c> for this API.</summary>
    public string? Source { get; init; }

    public IReadOnlyList<SecurityReportRow> Rows { get; init; } = Array.Empty<SecurityReportRow>();

    public IReadOnlyList<SecurityReportGroup> Groups { get; init; } = Array.Empty<SecurityReportGroup>();

    public bool LoginEnabled { get; init; }

    /// <summary>Installation profile; <c>null</c>: not set, both evaluations (internet/intranet) are shown.</summary>
    public SecurityProfile? Profile { get; init; }

    /// <summary>Profiles (internet = <c>true</c>) whose evaluation is shown for this instance.</summary>
    public IEnumerable<bool> ShownProfiles => new[] { true, false }.Where(internet => Profile.Shows(internet));

    /// <summary>The report of the instance could not be read (unreachable, decryption failed, ...).</summary>
    public string? Error { get; init; }

    public int Count(bool internet, SecurityStatus status)
        => Rows.Count(r => (internet ? r.Internet : r.Intranet) == status);
}

public class SecurityReport
{
    public SecurityReportInstance Api { get; init; } = new();

    /// <summary>Other instances (own webgis-portal, security:report-instances), read via their encrypted securityreport/data endpoint.</summary>
    public IReadOnlyList<SecurityReportInstance> Instances { get; set; } = Array.Empty<SecurityReportInstance>();

    public IEnumerable<SecurityReportInstance> AllInstances => new[] { Api }.Concat(Instances);

    public bool HasEndpointCredentials { get; init; }

    public IReadOnlyList<SubscriberSecurityRow>? Subscribers { get; set; }

    public bool SubscribersError { get; set; }
}
