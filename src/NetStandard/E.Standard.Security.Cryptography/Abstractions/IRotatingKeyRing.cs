using E.Standard.Security.Cryptography.Services;

namespace E.Standard.Security.Cryptography.Abstractions;

/// <summary>
/// Keys from <c>keys.rotation.config</c> for rotating (non persistent) crypto purposes.
/// </summary>
public interface IRotatingKeyRing
{
    RotatingKeySet Current { get; }

    /// <summary>
    /// Reloads <c>keys.rotation.config</c>. Throws if the file is invalid, the current keys are kept in this case.
    /// </summary>
    RotatingKeySet Reload();
}
