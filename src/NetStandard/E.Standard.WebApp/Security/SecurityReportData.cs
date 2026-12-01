using System.Text.Json;
using System.Text.Json.Serialization;

namespace E.Standard.WebApp.Security;

/// <summary>
/// Evaluated security report of an instance (webgis-api, webgis-portal), transferred (encrypted) to the
/// security report page of an API.
/// </summary>
public class SecurityReportData
{
    /// <summary>Kind of instance: <c>api</c> or <c>portal</c>.</summary>
    public string InstanceType { get; init; } = "";

    public string InstanceName { get; init; } = "";

    public string Version { get; init; } = "";

    public DateTime CreatedUtc { get; init; }

    public bool LoginEnabled { get; init; }

    /// <summary>Installation profile of the instance; <c>null</c>: not set (both evaluations are relevant).</summary>
    public SecurityProfile? Profile { get; init; }

    public IReadOnlyList<SecurityReportRow> Rows { get; init; } = Array.Empty<SecurityReportRow>();

    // enums as strings: robust if the enum members (order) differ between instance versions
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    public static SecurityReportData? FromJson(string json) => JsonSerializer.Deserialize<SecurityReportData>(json, JsonOptions);
}
