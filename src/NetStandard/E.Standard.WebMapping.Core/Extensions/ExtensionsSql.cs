using System;

namespace E.Standard.WebMapping.Core.Extensions;

public static class SqlExtensions
{
    static public string AppendWhereClause(this string filter, string appendFilter)
    {
        if (string.IsNullOrWhiteSpace(appendFilter))
        {
            return filter;
        }
        if (String.IsNullOrWhiteSpace(filter))
        {
            return appendFilter;
        }

        // always parenthesize: a clause must never be able to change the meaning of the other one (e.g. via "OR")
        return $"({filter}) and ({appendFilter})";
    }
}
