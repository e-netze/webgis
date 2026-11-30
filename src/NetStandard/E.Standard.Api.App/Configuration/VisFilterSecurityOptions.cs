namespace E.Standard.Api.App.Configuration;

/// <summary>
/// Options for the validation of values that end up in WHERE clauses of
/// vis filters (Darstellungsfilter), TOC vis filters and locked (row level) vis filters.
/// </summary>
/// <remarks>
/// Configurable via <c>api.config</c>
/// (bound by <c>ConfigurationServiceExtensions.BindVisFilterSecurityOptions</c>):
/// <list type="bullet">
/// <item><c>security:visfilter-value-validation</c> (strict|legacy) → <see cref="StrictValueValidation"/></item>
/// </list>
/// </remarks>
public class VisFilterSecurityOptions
{
    /// <summary>
    /// If true (default), vis filter argument values and request url parameters are escaped/validated
    /// before they are inserted into vis filter clauses, and request-supplied clauses (TOC vis filters)
    /// must be a single predicate (no comments, no statement separators, balanced quotes/parentheses).
    /// Set to false (<c>legacy</c>) only for compatibility with vis filters that rely on unvalidated values.
    /// </summary>
    public bool StrictValueValidation { get; set; } = true;
}
