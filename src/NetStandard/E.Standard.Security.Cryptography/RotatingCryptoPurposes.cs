using System;
using System.Collections.Generic;

namespace E.Standard.Security.Cryptography;

/// <summary>
/// Decides which purposes use the rotating keys (keys.rotation.config).
/// Every purpose rotates, except purposes whose results are persisted (saved maps, content html, ...):
/// these stay bound to the default key, otherwise persisted values would become invalid after a key rotation.
/// Add a purpose here only if its results are persisted.
/// </summary>
public static class RotatingCryptoPurposes
{
    private static readonly HashSet<string> PersistentPurposes = new(StringComparer.Ordinal)
    {
        CryptoPurposes.CustomServiceConnection,
        CryptoPurposes.PortalContentImage,
        CryptoPurposes.VisFilterSignature,
        CryptoPurposes.DynamicContentSignature,
    };

    public static bool IsRotating(string purpose) => !PersistentPurposes.Contains(purpose ?? String.Empty);
}
