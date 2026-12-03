using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace E.Standard.Configuration.Extensions;

static public class StringExtensions
{
    /// <summary>
    /// The configured path first (preferred), then the default _config directory of the application (Windows only).
    /// </summary>
    static public IEnumerable<string> PrependToDefaultConfigPaths(this string path)
    {
        if (Platform.SystemInfo.IsWindows)
        {
            return new[]
            {
                path,
                $"{Path.GetDirectoryName(Assembly.GetEntryAssembly().Location)}/_config"
            };
        }

        return new[] { path };
    }
}
