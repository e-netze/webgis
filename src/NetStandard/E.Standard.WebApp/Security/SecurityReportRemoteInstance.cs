namespace E.Standard.WebApp.Security;

/// <summary>Further instance (API or portal) whose report is read via its <c>securityreport/data</c> endpoint.</summary>
public record SecurityReportRemoteInstance(string? Name, string Url)
{
    /// <summary>Parses a comma separated list of <c>[name|]url</c> entries (e.g. <c>Staging|https://staging.example.com/api</c>).</summary>
    public static IReadOnlyList<SecurityReportRemoteInstance> ParseList(string? value)
        => (value ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(entry =>
            {
                var pos = entry.IndexOf('|');
                var name = pos < 0 ? null : entry[..pos].Trim();
                var url = (pos < 0 ? entry : entry[(pos + 1)..]).Trim().TrimEnd('/');

                return new SecurityReportRemoteInstance(String.IsNullOrEmpty(name) ? null : name, url);
            })
            .Where(i => i.Url.Length > 0)
            .ToArray();
}
