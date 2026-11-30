using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace E.Standard.Security.Core;

/// <summary>
/// Protection for vis filter (Darstellungsfilter) where clauses: validation of values that are inserted
/// into filter templates and of clauses supplied by the client. Violations throw <see cref="InputValidationException"/>.
/// </summary>
static public class VisFilterInjection
{
    // Values inserted outside of a SQL string literal must be simple tokens (numbers, dates, identifiers)
    private static readonly Regex UnquotedValue = new Regex(@"^[\p{L}\p{N}_.,:\-]*$", RegexOptions.Compiled);

    /// <summary>
    /// Replaces a placeholder in a filter template with a (user supplied) value.
    /// In strict mode the value is escaped if the placeholder is inside a string literal,
    /// otherwise only simple tokens are accepted.
    /// </summary>
    static public string ReplaceVisFilterPlaceholder(this string filter, string placeholder, string value, bool strict = true)
    {
        if (String.IsNullOrEmpty(filter) || String.IsNullOrEmpty(placeholder))
        {
            return filter;
        }

        value ??= String.Empty;

        if (!strict)
        {
            return filter.Replace(placeholder, value);
        }

        var sb = new StringBuilder();
        int pos = 0, index;

        while ((index = filter.IndexOf(placeholder, pos, StringComparison.Ordinal)) >= 0)
        {
            sb.Append(filter, pos, index - pos);

            if (IsInsideStringLiteral(filter, index))
            {
                if (value.Any(char.IsControl) || value.Contains('\\'))
                {
                    throw new InputValidationException("Invalid filter value");
                }
                sb.Append(value.Replace("'", "''"));
            }
            else
            {
                if (!UnquotedValue.IsMatch(value) || value.Contains("--"))
                {
                    throw new InputValidationException("Invalid filter value");
                }
                sb.Append(value);
            }

            pos = index + placeholder.Length;
        }

        sb.Append(filter, pos, filter.Length - pos);
        return sb.ToString();
    }

    /// <summary>
    /// Ensures that a where clause is a single, self-contained predicate: no statement separators, comments
    /// or control characters outside of string literals, balanced quotes and parentheses.
    /// </summary>
    static public void EnsureSafeVisFilterClause(this string clause)
    {
        if (String.IsNullOrWhiteSpace(clause))
        {
            return;
        }

        char quote = '\0';
        int depth = 0;

        for (int i = 0; i < clause.Length; i++)
        {
            char c = clause[i];

            if (quote != '\0')
            {
                if (c == quote)
                {
                    if (i + 1 < clause.Length && clause[i + 1] == quote)
                    {
                        i++;  // escaped quote
                    }
                    else
                    {
                        quote = '\0';
                    }
                }
                continue;
            }

            if (char.IsControl(c) && !char.IsWhiteSpace(c))
            {
                throw new InputValidationException("Invalid filter");
            }

            switch (c)
            {
                case '\'':
                case '"':
                    quote = c;
                    break;
                case ';':
                    throw new InputValidationException("Invalid filter");
                case '(':
                    depth++;
                    break;
                case ')':
                    if (--depth < 0)
                    {
                        throw new InputValidationException("Invalid filter");
                    }
                    break;
                case '-' when i + 1 < clause.Length && clause[i + 1] == '-':
                case '/' when i + 1 < clause.Length && clause[i + 1] == '*':
                case '*' when i + 1 < clause.Length && clause[i + 1] == '/':
                    throw new InputValidationException("Invalid filter");
            }
        }

        if (quote != '\0' || depth != 0)
        {
            throw new InputValidationException("Invalid filter");
        }
    }

    static private bool IsInsideStringLiteral(string text, int index)
    {
        // doubled quotes ('') keep the parity, so counting is sufficient
        int count = 0;
        for (int i = 0; i < index; i++)
        {
            if (text[i] == '\'')
            {
                count++;
            }
        }
        return count % 2 == 1;
    }
}
