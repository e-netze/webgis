using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

using E.Standard.Json;
using E.Standard.Security.Cryptography.Models;

namespace E.Standard.Security.Cryptography.Services;

public static class RotationKeysFile
{
    public const string FileName = "keys.rotation.config";
    public const int MinKeySize = 32;

    public static string FilePath(string directory) => Path.Combine(directory, FileName);

    public static RotationKeysModel Read(string filePath)
    {
        RotationKeysModel model;
        try
        {
            model = JSerializer.Deserialize<RotationKeysModel>(CryptoImpl.PseudoDecryptString(File.ReadAllText(filePath)));
        }
        catch (Exception ex) when (ex is not IOException and not UnauthorizedAccessException)
        {
            throw new InvalidOperationException(
                $"{filePath}: the file is corrupt or not a valid {FileName} " +
                $"(do not edit it manually; restore it or create a new one with webgis.deploy). Details: {ex.Message}", ex);
        }

        if (model is null)
        {
            throw new InvalidOperationException($"{filePath}: invalid content");
        }

        model.Keys ??= Array.Empty<RotationKeyModel>();

        return model;
    }

    public static void Write(string filePath, RotationKeysModel model)
    {
        Validate(model, filePath);

        var directory = Path.GetDirectoryName(filePath);
        if (!String.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(filePath, CryptoImpl.PseudoEncryptString(JSerializer.Serialize(model, pretty: true)));
    }

    public static RotationKeyModel CreateKey(string status)
        => new RotationKeyModel()
        {
            Id = $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(2)).ToLowerInvariant()}",
            Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(MinKeySize)),
            Status = status,
            Created = DateTime.UtcNow
        };

    public static void Validate(RotationKeysModel model, string source)
    {
        var keys = model?.Keys ?? Array.Empty<RotationKeyModel>();

        foreach (var key in keys)
        {
            if (String.IsNullOrWhiteSpace(key?.Id))
            {
                throw new InvalidOperationException($"{source}: key without id");
            }

            if (key.Status != RotationKeyStatus.Active && key.Status != RotationKeyStatus.Accepted)
            {
                throw new InvalidOperationException($"{source}: key '{key.Id}' has an invalid status '{key.Status}'");
            }

            byte[] keyBytes;
            try
            {
                keyBytes = Convert.FromBase64String(key.Key ?? String.Empty);
            }
            catch (FormatException)
            {
                throw new InvalidOperationException($"{source}: key '{key.Id}' is not base64");
            }

            if (keyBytes.Length < MinKeySize)
            {
                throw new InvalidOperationException($"{source}: key '{key.Id}' is too short (min. {MinKeySize} bytes)");
            }
        }

        if (keys.GroupBy(k => k.Id).Any(g => g.Count() > 1))
        {
            throw new InvalidOperationException($"{source}: duplicate key ids");
        }

        if (keys.Count(k => k.Status == RotationKeyStatus.Active) > 1)
        {
            throw new InvalidOperationException($"{source}: more than one active key");
        }
    }

    /// <summary>
    /// Loads the key set from the directory. Returns <see cref="RotatingKeySet.Empty"/> if the file does not exist,
    /// throws if the file is invalid.
    /// </summary>
    public static RotatingKeySet Load(string directory)
    {
        if (String.IsNullOrEmpty(directory))
        {
            return RotatingKeySet.Empty;
        }

        var filePath = FilePath(directory);
        if (!File.Exists(filePath))
        {
            return RotatingKeySet.Empty;
        }

        var model = Read(filePath);
        Validate(model, filePath);

        return new RotatingKeySet(
            model.Keys.Select(k => new RotatingKey(k.Id,
                                                   Convert.FromBase64String(k.Key),
                                                   k.Status == RotationKeyStatus.Active,
                                                   k.Created)),
            filePath);
    }
}
