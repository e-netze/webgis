namespace E.Standard.WebMapping.Core.Logging.Abstraction;

/// <summary>
/// Controls how (or whether) an end-user's username is written into performance/exception log
/// entries - configurable globally via the <c>Api:logging-username-mode</c> setting, honored by
/// every <see cref="IGeoServicePerformanceLogger"/>/<see cref="IExceptionLogger"/> implementation
/// (CSV/Microsoft/database), so customers can choose the right trade-off between traceability
/// and privacy for their deployment. See <see cref="UsernameLogging"/> for the shared
/// implementation.
/// </summary>
public enum UsernameLoggingMode
{
    /// <summary>The username is not logged at all.</summary>
    None,

    /// <summary>The username is logged as-is (backward-compatible default).</summary>
    PlainText,

    /// <summary>
    /// Only a one-way SHA-256 hash of the (trimmed, lowercased) username is logged - lets an
    /// administrator recognize "the same user" across log rows without persisting the actual
    /// username.
    /// </summary>
    Hash,

    /// <summary>
    /// Only the domain is logged (<c>user@Example.com</c> =&gt; <c>example.com</c>,
    /// <c>nt-user::DOM\user</c> =&gt; <c>nt-user::dom</c>); without a domain only the WebGIS prefix
    /// (e.g. <c>subscriber::</c>) or nothing.
    /// </summary>
    Domain,

    /// <summary>
    /// The user part is replaced by <c>*</c>, prefix and domain are kept
    /// (<c>user@example.com</c> =&gt; <c>*@example.com</c>, no domain =&gt; <c>*</c>).
    /// </summary>
    Masked,

    /// <summary>
    /// Like <see cref="Masked"/>, but the user part is replaced by the <see cref="Hash"/> of the
    /// whole username (<c>&lt;hash&gt;@example.com</c>) - distinguishes users per domain.
    /// </summary>
    DomainHash,

    /// <summary>
    /// Like <see cref="Masked"/>, but the first two characters of the user part stay visible
    /// (<c>user@example.com</c> =&gt; <c>us***@example.com</c>; two or fewer characters =&gt; <c>***</c>).
    /// </summary>
    Partial,

    /// <summary>
    /// Only the WebGIS user prefix is logged (e.g. <c>nt-user::</c>, <c>subscriber::</c>); nothing
    /// if the username has no prefix.
    /// </summary>
    Prefix,
}
