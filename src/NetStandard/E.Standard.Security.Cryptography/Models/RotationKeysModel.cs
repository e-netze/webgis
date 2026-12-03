using System;

namespace E.Standard.Security.Cryptography.Models;

/// <summary>
/// Content of <c>keys.rotation.config</c> (pseudo encrypted json, next to <c>keys.config</c>).
/// </summary>
public class RotationKeysModel
{
    public RotationKeyModel[] Keys { get; set; }
}

public class RotationKeyModel
{
    public string Id { get; set; }

    /// <summary>
    /// Base64 encoded random key (at least 32 bytes)
    /// </summary>
    public string Key { get; set; }

    /// <summary>
    /// <see cref="RotationKeyStatus.Active"/> or <see cref="RotationKeyStatus.Accepted"/>
    /// </summary>
    public string Status { get; set; }

    public DateTime Created { get; set; }
}

public static class RotationKeyStatus
{
    public const string Active = "active";
    public const string Accepted = "accepted";
}
