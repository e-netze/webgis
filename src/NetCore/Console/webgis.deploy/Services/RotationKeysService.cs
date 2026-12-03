#nullable enable

using E.Standard.Security.Cryptography.Models;
using E.Standard.Security.Cryptography.Services;

namespace webgis.deploy.Services;

/// <summary>
/// Manages keys.rotation.config in the deploy repository (root directory).
/// Every deployment copies the file to {webgis-repository}/security/keys.
/// </summary>
internal class RotationKeysService
{
    private readonly DeployRepositoryService _deployRepositoryService;

    public RotationKeysService(DeployRepositoryService deployRepositoryService)
    {
        _deployRepositoryService = deployRepositoryService;
    }

    public string FilePath => RotationKeysFile.FilePath(_deployRepositoryService.RepositoryRootDirectoryInfo().FullName);

    public bool Exists => File.Exists(FilePath);

    public void Create(bool active, bool force)
    {
        if (Exists && !force)
        {
            throw new Exception($"{FilePath} already exists. Use --force to replace all existing keys (all sessions/tokens of the existing keys become invalid)");
        }

        var key = RotationKeysFile.CreateKey(active ? RotationKeyStatus.Active : RotationKeyStatus.Accepted);
        RotationKeysFile.Write(FilePath, new RotationKeysModel() { Keys = [key] });

        Console.WriteLine($"Created {FilePath} with key {key.Id} ({key.Status})");
    }

    public void Add()
    {
        var model = ReadExisting();
        var key = RotationKeysFile.CreateKey(RotationKeyStatus.Accepted);

        model.Keys = [.. model.Keys, key];
        RotationKeysFile.Write(FilePath, model);

        Console.WriteLine($"Added key {key.Id} ({key.Status})");
    }

    public void Activate(string id)
    {
        var model = ReadExisting();
        var key = FindKey(model, id);

        foreach (var k in model.Keys)
        {
            k.Status = RotationKeyStatus.Accepted;
        }
        key.Status = RotationKeyStatus.Active;

        RotationKeysFile.Write(FilePath, model);

        Console.WriteLine($"Activated key {key.Id}");
    }

    public void Remove(string id)
    {
        var model = ReadExisting();
        var key = FindKey(model, id);

        if (key.Status == RotationKeyStatus.Active)
        {
            throw new Exception($"Key {key.Id} is active. Activate another key first");
        }

        model.Keys = model.Keys.Where(k => k != key).ToArray();
        RotationKeysFile.Write(FilePath, model);

        Console.WriteLine($"Removed key {key.Id}");
    }

    public void List()
    {
        if (!Exists)
        {
            Console.WriteLine($"{FilePath} not exists: the DefaultPassword from keys.config is used");
            return;
        }

        var model = RotationKeysFile.Read(FilePath);

        Console.WriteLine(FilePath);
        if (!model.Keys.Any(k => k.Status == RotationKeyStatus.Active))
        {
            Console.WriteLine("no active key: the DefaultPassword from keys.config is used for encryption");
        }
        foreach (var key in model.Keys.OrderByDescending(k => k.Status == RotationKeyStatus.Active).ThenBy(k => k.Created))
        {
            Console.WriteLine($"  {key.Id}  {key.Status,-8}  created {key.Created:yyyy-MM-dd HH:mm} UTC");
        }
    }

    /// <summary>
    /// Copies the file (overwrite) to the target keys directory. Does nothing, if the file does not exist in the deploy repository.
    /// </summary>
    public void CopyTo(string targetPath)
    {
        if (!Exists)
        {
            return;
        }

        RotationKeysFile.Validate(RotationKeysFile.Read(FilePath), FilePath);

        if (!Directory.Exists(targetPath))
        {
            Directory.CreateDirectory(targetPath);
        }

        File.Copy(FilePath, RotationKeysFile.FilePath(targetPath), overwrite: true);

        Console.WriteLine($"Copied {RotationKeysFile.FileName} to {targetPath}");
    }

    private RotationKeysModel ReadExisting()
    {
        if (!Exists)
        {
            throw new Exception($"{FilePath} not exists. Use --keys-rotation-create first");
        }

        return RotationKeysFile.Read(FilePath);
    }

    private static RotationKeyModel FindKey(RotationKeysModel model, string id)
        => model.Keys.FirstOrDefault(k => k.Id == id)
           ?? throw new Exception($"Key {id} not found");
}
