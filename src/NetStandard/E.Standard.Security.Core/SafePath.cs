using System;
using System.IO;

namespace E.Standard.Security.Core;

static public class SafePath
{
    /// <summary>
    /// Combines a root directory with a single file/directory name (from user input) and a fixed suffix.
    /// Returns null if the name is empty, contains path separators, ".." or a drive/volume specifier,
    /// or if the resolved path would leave the root directory.
    /// </summary>
    static public string CombineName(string root, string name, string suffix = "")
    {
        if (String.IsNullOrWhiteSpace(root) || !IsValidName(name))
        {
            return null;
        }

        string rootFullPath = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                              + Path.DirectorySeparatorChar;
        string fullPath = Path.GetFullPath(Path.Combine(rootFullPath, name + (suffix ?? "")));

        return fullPath.StartsWith(rootFullPath, StringComparison.OrdinalIgnoreCase) ? fullPath : null;
    }

    /// <summary>
    /// Combines a root directory with a relative path (from user input) that may contain subdirectories.
    /// Returns null if the path is empty, rooted, contains ".." or a drive/volume specifier,
    /// or if the resolved path would leave the root directory.
    /// </summary>
    static public string CombineRelativePath(string root, string relativePath)
    {
        if (String.IsNullOrWhiteSpace(root) || String.IsNullOrWhiteSpace(relativePath))
        {
            return null;
        }

        string normalized = relativePath.Replace('\\', '/');
        if (normalized.Contains("..")
            || normalized.StartsWith("/")
            || normalized.IndexOfAny(new[] { ':', '\0' }) >= 0
            || Path.IsPathRooted(normalized))
        {
            return null;
        }

        string rootFullPath = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                              + Path.DirectorySeparatorChar;
        string fullPath = Path.GetFullPath(Path.Combine(rootFullPath, normalized));

        return fullPath.StartsWith(rootFullPath, StringComparison.OrdinalIgnoreCase) ? fullPath : null;
    }

    static public bool IsValidName(string name)
    {
        if (String.IsNullOrWhiteSpace(name) || name.Contains(".."))
        {
            return false;
        }

        return name.IndexOfAny(new[] { '/', '\\', ':', '\0' }) < 0
            && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
    }

    /// <summary>
    /// Checks a relative path part (may contain subdirectories). Empty parts are valid.
    /// Invalid: rooted paths, drive specifiers and segments that only consist of dots ("..", "...").
    /// </summary>
    static public bool IsValidRelativePathPart(string part)
    {
        if (String.IsNullOrEmpty(part))
        {
            return true;
        }

        if (Path.IsPathRooted(part) || part.IndexOf(':') == 1)
        {
            return false;
        }

        foreach (var segment in part.Split('/', '\\'))
        {
            var trimmed = segment.Trim();
            if (trimmed.Length > 1 && trimmed.Trim('.').Length == 0)  // "..", "...", ".. "
            {
                return false;
            }
        }

        return true;
    }

    static public void ThrowIfInvalidRelativePathPart(string part, string message = "Invalid path")
    {
        if (!IsValidRelativePathPart(part))
        {
            throw new ArgumentException(message);
        }
    }
}
