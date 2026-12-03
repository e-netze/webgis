using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace E.Standard.Security.Cryptography.Services;

public sealed class RotatingKey
{
    internal RotatingKey(string id, byte[] key, bool isActive, DateTime created)
    {
        Id = id;
        Key = key;
        IsActive = isActive;
        Created = created;
    }

    public string Id { get; }
    internal byte[] Key { get; }
    public bool IsActive { get; }
    public DateTime Created { get; }
}

/// <summary>
/// Immutable snapshot of the keys from <c>keys.rotation.config</c>.
/// Without an active key the default key (keys.config DefaultPassword) is still used for new values and accepted,
/// with an active key the default key is not accepted anymore for rotating purposes.
/// </summary>
public sealed class RotatingKeySet
{
    public static readonly RotatingKeySet Empty = new RotatingKeySet(Array.Empty<RotatingKey>(), null);

    internal RotatingKeySet(IEnumerable<RotatingKey> keys, string sourcePath)
    {
        Keys = keys.OrderByDescending(k => k.IsActive).ToArray();
        Active = Keys.FirstOrDefault(k => k.IsActive);
        SourcePath = sourcePath;
        Fingerprint = Keys.Count == 0
            ? String.Empty
            : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                $"active:{Active?.Id};accepted:{String.Join(",", Keys.Where(k => !k.IsActive).Select(k => k.Id).OrderBy(id => id, StringComparer.Ordinal))}")))
                .Substring(0, 16);
    }

    public RotatingKey Active { get; }

    /// <summary>
    /// All keys, the active key first
    /// </summary>
    public IReadOnlyList<RotatingKey> Keys { get; }

    public string SourcePath { get; }

    /// <summary>
    /// Hash of the key ids and their status (never of the key material). Equal on instances that share the same keys.
    /// </summary>
    public string Fingerprint { get; }

    /// <summary>
    /// Returns the keys for a rotating purpose: the first one is used to encrypt/sign, all are accepted to decrypt/verify.
    /// </summary>
    internal IReadOnlyList<T> Candidates<T>(T defaultKey, Func<byte[], T> map)
    {
        var keys = Keys.Select(k => map(k.Key));

        return (Active is null ? keys.Prepend(defaultKey) : keys).ToArray();
    }
}
