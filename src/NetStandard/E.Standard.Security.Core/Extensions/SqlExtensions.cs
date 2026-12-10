using System;
using System.Globalization;

namespace E.Standard.Security.Core.Extensions;

static public class SqlExtensions
{
    /// <summary>
    /// Escapes a value for use inside a single quoted SQL string literal (without the surrounding quotes)
    /// </summary>
    static public string EscapeSqlLiteral(this string value)
        => (value ?? String.Empty).Replace("'", "''");

    /// <summary>
    /// quoted: returns an escaped, single quoted SQL string literal.
    /// not quoted: only numbers and true/false are allowed, otherwise an ArgumentException is thrown.
    /// </summary>
    static public string ToSafeSqlValue(this string value, bool quoted)
    {
        if (quoted)
        {
            return $"'{value.EscapeSqlLiteral()}'";
        }

        if (Double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _)
            || "true".Equals(value, StringComparison.OrdinalIgnoreCase)
            || "false".Equals(value, StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        throw new ArgumentException($"Invalid numeric query builder value: {value}");
    }
}
