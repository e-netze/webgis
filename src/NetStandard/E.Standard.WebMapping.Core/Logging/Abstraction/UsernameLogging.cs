#nullable enable

using System;
using System.Security.Cryptography;
using System.Text;

namespace E.Standard.WebMapping.Core.Logging.Abstraction;

/// <summary>
/// Shared implementation of <see cref="UsernameLoggingMode"/> - applies the configured mode to a
/// raw username, so every logger backend (CSV/Microsoft/database) treats all modes identically.
/// </summary>
public static class UsernameLogging
{
    /// <summary>
    /// Returns <paramref name="username"/> transformed per <paramref name="mode"/> - see the
    /// individual <see cref="UsernameLoggingMode"/> members. <c>null</c> for
    /// <see cref="UsernameLoggingMode.None"/>, an empty/whitespace-only input, or when the mode
    /// leaves nothing to log (e.g. <see cref="UsernameLoggingMode.Prefix"/> without a prefix).
    /// </summary>
    public static string? Apply(UsernameLoggingMode mode, string? username)
    {
        if (String.IsNullOrWhiteSpace(username) || mode == UsernameLoggingMode.None)
        {
            return null;
        }

        switch (mode)
        {
            case UsernameLoggingMode.PlainText:
                return username;
            case UsernameLoggingMode.Hash:
                return Hash(username);
        }

        var parts = UsernameParts.Parse(username);

        return mode switch
        {
            UsernameLoggingMode.Domain => parts.Domain is not null
                ? parts.Prefix + parts.Domain
                : NullIfEmpty(parts.Prefix),
            UsernameLoggingMode.Masked => parts.Compose("*"),
            UsernameLoggingMode.DomainHash => parts.Compose(Hash(username)),
            UsernameLoggingMode.Partial => parts.Compose(
                parts.User.Length <= 2 ? "***" : parts.User.Substring(0, 2) + "***"),
            UsernameLoggingMode.Prefix => NullIfEmpty(parts.Prefix),
            _ => username,
        };
    }

    private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;

    /// <summary>
    /// A username split into WebGIS prefix (<c>nt-user::</c>, <c>subscriber::</c>, ... incl. the
    /// <c>::</c>, or empty), domain (trimmed + lowercased, or <c>null</c>) and user part.
    /// <c>DOMAIN\user</c> takes precedence over <c>user@domain</c> (last <c>@</c>); an empty
    /// domain or user part counts as "no domain".
    /// </summary>
    private sealed record UsernameParts(string Prefix, string? Domain, string User, bool BackslashFormat)
    {
        public static UsernameParts Parse(string username)
        {
            string rest = username.Trim();
            string prefix = String.Empty;

            int prefixEnd = rest.IndexOf("::", StringComparison.Ordinal);
            if (prefixEnd >= 0)
            {
                prefix = rest.Substring(0, prefixEnd + 2);
                rest = rest.Substring(prefixEnd + 2).Trim();
            }

            int backslash = rest.IndexOf('\\');
            if (backslash > 0 && backslash < rest.Length - 1)
            {
                return new UsernameParts(prefix, rest.Substring(0, backslash).Trim().ToLowerInvariant(), rest.Substring(backslash + 1), true);
            }

            int at = rest.LastIndexOf('@');
            if (at > 0 && at < rest.Length - 1)
            {
                return new UsernameParts(prefix, rest.Substring(at + 1).Trim().ToLowerInvariant(), rest.Substring(0, at), false);
            }

            return new UsernameParts(prefix, null, rest, false);
        }

        public string Compose(string user) => Domain switch
        {
            null => Prefix + user,
            _ when BackslashFormat => $"{Prefix}{Domain}\\{user}",
            _ => $"{Prefix}{user}@{Domain}",
        };
    }

    /// <summary>
    /// SHA-256 of the trimmed, invariant-lowercased <paramref name="username"/>, hex-encoded (64
    /// lowercase characters) - not salted by design, so the same user always hashes identically
    /// regardless of casing (needed to recognize "the same user" across log rows); this is a
    /// one-way anonymization/pseudonymization hash, not a password hash.
    /// </summary>
    public static string Hash(string username)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(username.Trim().ToLowerInvariant()));

        var sb = new StringBuilder(hash.Length * 2);
        foreach (byte b in hash)
        {
            sb.Append(b.ToString("x2"));
        }

        return sb.ToString();
    }
}
