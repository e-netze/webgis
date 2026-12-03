using System;

using E.Standard.Security.Cryptography.Abstractions;

using Microsoft.Extensions.Options;

namespace E.Standard.Security.Cryptography.Services;

public class RotatingKeyRing : IRotatingKeyRing
{
    private readonly string _keysDirectory;
    private readonly object _reloadLock = new object();
    private volatile RotatingKeySet _current;

    public RotatingKeyRing(IOptions<CryptoServiceOptions> options)
    {
        _keysDirectory = options.Value.KeysDirectory;
        _current = Load();
    }

    public RotatingKeySet Current => _current;

    public RotatingKeySet Reload()
    {
        lock (_reloadLock)
        {
            return _current = Load();
        }
    }

    private RotatingKeySet Load()
    {
        var keySet = RotationKeysFile.Load(_keysDirectory);

        Console.WriteLine(keySet.Keys.Count == 0
            ? $"Rotating security keys: none ({RotationKeysFile.FileName} not found)"
            : $"Rotating security keys: {keySet.SourcePath} - active: {keySet.Active?.Id ?? "<default key>"}, keys: {keySet.Keys.Count}");

        return keySet;
    }
}
