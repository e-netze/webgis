namespace E.Standard.Api.App.Configuration;

/// <summary>
/// Security options for HMAC authenticated API requests.
/// </summary>
/// <remarks>
/// Configurable via <c>api.config</c>, section <c>security</c>
/// (bound by <c>ConfigurationServiceExtensions.BindHmacSecurityOptions</c>):
/// <list type="bullet">
/// <item><c>security:hmac-key-lifetime-minutes</c> → <see cref="HmacKeyLifetimeMinutes"/></item>
/// <item><c>security:hmac-min-version</c> (1|2) → <see cref="HmacMinVersion"/></item>
/// <item><c>security:hmac-max-clock-skew-seconds</c> → <see cref="HmacMaxClockSkewSeconds"/></item>
/// </list>
/// </remarks>
public class HmacSecurityOptions
{
    /// <summary>
    /// Lifetime of HMAC keys created by the API (requesthmac for API clients). 0 = cache default (7 days).
    /// </summary>
    public int HmacKeyLifetimeMinutes { get; set; } = 0;

    /// <summary>
    /// Requests signed with an older HMAC (public key) version are rejected. 1 = all versions allowed.
    /// </summary>
    public int HmacMinVersion { get; set; } = 1;

    /// <summary>
    /// Maximum difference between the request timestamp (hmac_ts) and the server time, in both directions.
    /// </summary>
    public int HmacMaxClockSkewSeconds { get; set; } = 60;
}
