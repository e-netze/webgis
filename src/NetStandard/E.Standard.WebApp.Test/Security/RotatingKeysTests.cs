using System;
using System.IO;

using E.Standard.Security.Cryptography;
using E.Standard.Security.Cryptography.Abstractions;
using E.Standard.Security.Cryptography.Models;
using E.Standard.Security.Cryptography.Services;

using Microsoft.Extensions.Options;

namespace E.Standard.WebApp.Test.Security;

public class RotatingKeysTests : IDisposable
{
    private const string RotatingPurpose = CryptoPurposes.ApiAuthCookie;
    private const string PersistentPurpose = CryptoPurposes.VisFilterSignature;

    private readonly string _keysDirectory = Path.Combine(Path.GetTempPath(), $"webgis-rk-tests-{Guid.NewGuid():N}");
    private readonly IOptions<CryptoServiceOptions> _options;

    public RotatingKeysTests()
    {
        Directory.CreateDirectory(_keysDirectory);

        var options = new CryptoServiceOptions();
        options.SetDefaultPassword("a-default-password-with-at-least-32-chars");
        _options = Microsoft.Extensions.Options.Options.Create(options);
    }

    public void Dispose() => Directory.Delete(_keysDirectory, recursive: true);

    private class TestKeyRing : IRotatingKeyRing
    {
        private readonly string _directory;

        public TestKeyRing(string directory)
        {
            _directory = directory;
            Current = RotationKeysFile.Load(directory);
        }

        public RotatingKeySet Current { get; private set; }

        public RotatingKeySet Reload() => Current = RotationKeysFile.Load(_directory);
    }

    private TestKeyRing KeyRing(params RotationKeyModel[] keys)
    {
        RotationKeysFile.Write(RotationKeysFile.FilePath(_keysDirectory), new RotationKeysModel() { Keys = keys });

        return new TestKeyRing(_keysDirectory);
    }

    private CryptoService Crypto(IRotatingKeyRing? keyRing = null) => new CryptoService(_options, keyRing);

    private static RotationKeyModel Accepted() => RotationKeysFile.CreateKey(RotationKeyStatus.Accepted);
    private static RotationKeyModel Active() => RotationKeysFile.CreateKey(RotationKeyStatus.Active);

    [Fact]
    public void WithoutFile_BehavesLikeWithoutKeyRing()
    {
        var withoutRing = Crypto();
        var withEmptyRing = Crypto(new TestKeyRing(_keysDirectory));

        Assert.True(withEmptyRing.TryDecryptAuthenticated(withoutRing.EncryptAuthenticated("text", RotatingPurpose), RotatingPurpose, out var text));
        Assert.Equal("text", text);
        Assert.Equal(withoutRing.SignText("text", RotatingPurpose), withEmptyRing.SignText("text", RotatingPurpose));
    }

    [Fact]
    public void AcceptedOnly_EncryptsWithDefaultPassword_AndAcceptsFileKeys()
    {
        var key = Accepted();
        var accepted = Crypto(KeyRing(key));

        Assert.True(Crypto().TryDecryptAuthenticated(accepted.EncryptAuthenticated("text", RotatingPurpose), RotatingPurpose, out _));

        key.Status = RotationKeyStatus.Active;
        var active = Crypto(KeyRing(key));

        Assert.True(accepted.TryDecryptAuthenticated(active.EncryptAuthenticated("text", RotatingPurpose), RotatingPurpose, out var text));
        Assert.Equal("text", text);
        Assert.True(accepted.TryVerifyText(active.SignText("text", RotatingPurpose), RotatingPurpose, out _));
    }

    [Fact]
    public void ActiveKey_RejectsDefaultPasswordForRotatingPurposes()
    {
        var active = Crypto(KeyRing(Active()));

        Assert.False(active.TryDecryptAuthenticated(Crypto().EncryptAuthenticated("text", RotatingPurpose), RotatingPurpose, out _));
        Assert.False(active.TryVerifyText(Crypto().SignText("text", RotatingPurpose), RotatingPurpose, out _));
        Assert.False(Crypto().TryDecryptAuthenticated(active.EncryptAuthenticated("text", RotatingPurpose), RotatingPurpose, out _));
    }

    [Fact]
    public void ActiveKey_KeepsDefaultPasswordForPersistentPurposes()
    {
        var active = Crypto(KeyRing(Active()));

        Assert.Equal(Crypto().SignText("text", PersistentPurpose), active.SignText("text", PersistentPurpose));
        Assert.True(Crypto().TryDecryptAuthenticated(active.EncryptAuthenticated("text", PersistentPurpose), PersistentPurpose, out _));
    }

    [Fact]
    public void RemovedKey_IsRejectedAfterReload()
    {
        var oldKey = Active();
        var newKey = Accepted();
        var keyRing = KeyRing(oldKey, newKey);
        var crypto = Crypto(keyRing);
        var encrypted = crypto.EncryptAuthenticated("text", RotatingPurpose);

        oldKey.Status = RotationKeyStatus.Accepted;
        newKey.Status = RotationKeyStatus.Active;
        RotationKeysFile.Write(RotationKeysFile.FilePath(_keysDirectory), new RotationKeysModel() { Keys = [oldKey, newKey] });
        keyRing.Reload();
        Assert.True(crypto.TryDecryptAuthenticated(encrypted, RotatingPurpose, out _));

        RotationKeysFile.Write(RotationKeysFile.FilePath(_keysDirectory), new RotationKeysModel() { Keys = [newKey] });
        keyRing.Reload();
        Assert.False(crypto.TryDecryptAuthenticated(encrypted, RotatingPurpose, out _));
    }

    [Fact]
    public void InvalidFile_IsRejected()
    {
        Assert.Throws<InvalidOperationException>(() => KeyRing(Active(), Active()));

        File.WriteAllText(RotationKeysFile.FilePath(_keysDirectory),
            CryptoImpl.PseudoEncryptString("{\"Keys\":[{\"Id\":\"x\",\"Key\":\"c2hvcnQ=\",\"Status\":\"active\"}]}"));
        Assert.Throws<InvalidOperationException>(() => RotationKeysFile.Load(_keysDirectory));

        File.WriteAllText(RotationKeysFile.FilePath(_keysDirectory), "enc::corrupt");
        var ex = Assert.Throws<InvalidOperationException>(() => RotationKeysFile.Load(_keysDirectory));
        Assert.Contains(RotationKeysFile.FileName, ex.Message);
    }

    [Fact]
    public void Jwt_ValidatesTokensOfAcceptedKeys_AndRejectsRemovedKeys()
    {
        var oldKey = Active();
        var newKey = Accepted();
        var keyRing = KeyRing(oldKey, newKey);
        var jwt = new JwtAccessTokenService(_options, keyRing);
        var token = jwt.GenerateToken("user", 5);

        Assert.Throws<Microsoft.IdentityModel.Tokens.SecurityTokenException>(() => new JwtAccessTokenService(_options).ValidateToken(token));

        newKey.Status = RotationKeyStatus.Active;
        RotationKeysFile.Write(RotationKeysFile.FilePath(_keysDirectory), new RotationKeysModel() { Keys = [newKey] });
        Assert.Equal("user", jwt.ValidatedName(token));

        keyRing.Reload();
        Assert.Throws<Microsoft.IdentityModel.Tokens.SecurityTokenException>(() => jwt.ValidateToken(token));
    }

    [Fact]
    public void Jwt_WithoutActiveKey_StaysCompatibleWithDefaultPassword()
    {
        var token = new JwtAccessTokenService(_options).GenerateToken("user", 5);

        Assert.Equal("user", new JwtAccessTokenService(_options, KeyRing(Accepted())).ValidatedName(token));
    }
}
