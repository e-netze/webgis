namespace E.Standard.Parsing;

public enum ExpressionSyntax
{
    LegacyTemplate,
    StructuredExpression
}

public static class ExpressionClassifier
{
    public static ExpressionSyntax Classify(string? expression)
    {
        var source = expression?.Trim() ?? String.Empty;
        if (source.Length == 0)
        {
            return ExpressionSyntax.LegacyTemplate;
        }

        if (Char.IsDigit(source[0]))
        {
            return StartsWithNumberExpression(source)
                ? ExpressionSyntax.StructuredExpression
                : ExpressionSyntax.LegacyTemplate;
        }

        if (source[0] is '"' or '(' or '-' or '!'
            || StartsWithKeywordExpression(source, "true")
            || StartsWithKeywordExpression(source, "false")
            || StartsWithKeywordExpression(source, "null"))
        {
            return ExpressionSyntax.StructuredExpression;
        }

        var inString = false;
        var inField = false;
        var escaped = false;
        var startsWithField = source[0] == '[';
        for (var i = 0; i < source.Length; i++)
        {
            var current = source[i];
            if (inString)
            {
                if (escaped)
                {
                    escaped = false;
                }
                else if (current == '\\')
                {
                    escaped = true;
                }
                else if (current == '"')
                {
                    inString = false;
                }

                continue;
            }

            if (inField)
            {
                if (current == ']')
                {
                    inField = false;
                }

                continue;
            }

            if (current == '"')
            {
                inString = true;
                continue;
            }

            if (current == '[')
            {
                inField = true;
                continue;
            }

            if (startsWithField && "+-*/%<>=&|!".Contains(current))
            {
                return ExpressionSyntax.StructuredExpression;
            }
        }

        var identifierLength = 0;
        while (identifierLength < source.Length
               && (Char.IsLetterOrDigit(source[identifierLength]) || source[identifierLength] == '_'))
        {
            identifierLength++;
        }

        while (identifierLength < source.Length && Char.IsWhiteSpace(source[identifierLength]))
        {
            identifierLength++;
        }

        return identifierLength < source.Length && source[identifierLength] == '('
            ? ExpressionSyntax.StructuredExpression
            : ExpressionSyntax.LegacyTemplate;
    }

    // A leading number is only structured if followed by an operator or the end,
    // e.g. "42" or "1 + [X]" - but not legacy templates like "1:[SCALE]" or "10:00 Uhr".
    private static bool StartsWithNumberExpression(string source)
    {
        var position = 0;
        while (position < source.Length && (Char.IsDigit(source[position]) || source[position] == '.'))
        {
            position++;
        }

        while (position < source.Length && Char.IsWhiteSpace(source[position]))
        {
            position++;
        }

        return position == source.Length
            || "+-*/%<>=&|!".Contains(source[position]);
    }

    private static bool StartsWithKeywordExpression(string source, string keyword)
    {
        if (!source.StartsWith(keyword, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var position = keyword.Length;
        while (position < source.Length && Char.IsWhiteSpace(source[position]))
        {
            position++;
        }

        return position == source.Length
            || "+-*/%<>=&|!".Contains(source[position]);
    }
}
