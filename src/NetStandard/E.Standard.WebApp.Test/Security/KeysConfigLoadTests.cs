using System;
using System.IO;

using E.Standard.Security.Cryptography;
using E.Standard.Security.Cryptography.Services;

namespace E.Standard.WebApp.Test.Security;

public class KeysConfigLoadTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"webgis-keys-tests-{Guid.NewGuid():N}");
    private readonly string _preferred;
    private readonly string _fallback;

    public KeysConfigLoadTests()
    {
        _preferred = Path.Combine(_root, "shared");
        _fallback = Path.Combine(_root, "_config");
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static CryptoServiceOptions Load(params string[] paths)
    {
        var options = new CryptoServiceOptions();
        options.LoadOrCreate(paths, typeof(CustomPasswords));
        return options;
    }

    [Fact]
    public void FirstExistingPath_Wins_IncludingCustomPasswords()
    {
        var preferred = Load(_preferred);
        var fallback = Load(_fallback);

        var options = Load(_preferred, _fallback);

        Assert.Equal(preferred.DefaultPassword, options.DefaultPassword);
        Assert.Equal(preferred.GetCustomPassword((int)CustomPasswords.ApiStoragePassword),
                     options.GetCustomPassword((int)CustomPasswords.ApiStoragePassword));
        Assert.NotEqual(fallback.DefaultPassword, options.DefaultPassword);
        Assert.Equal(new DirectoryInfo(_preferred).FullName, options.KeysDirectory);
    }

    [Fact]
    public void OnlyFallbackExists_IsLoaded_AndNothingIsCreated()
    {
        var fallback = Load(_fallback);

        var options = Load(_preferred, _fallback);

        Assert.Equal(fallback.DefaultPassword, options.DefaultPassword);
        Assert.False(File.Exists(Path.Combine(_preferred, "keys.config")));
    }

    [Fact]
    public void NoneExists_IsCreatedInFirstPath()
    {
        var options = Load(_preferred, _fallback);

        Assert.True(File.Exists(Path.Combine(_preferred, "keys.config")));
        Assert.False(File.Exists(Path.Combine(_fallback, "keys.config")));
        Assert.Equal(options.DefaultPassword, Load(_preferred).DefaultPassword);
    }
}
