using System;
using System.IO;
using System.Threading.Tasks;

using E.Standard.Web.Abstractions;
using E.Standard.Web.Extensions;

using gView.GraphicsEngine.Abstraction;

namespace E.Standard.WebMapping.Core.Extensions;

static public class HttpServiceExtensions
{
    async static public Task<IBitmap> GetImageAsync(this IHttpService httpService,
                                                  string imagePath,
                                                  string imageUrl,
                                                  string outputPath = null)
    {
        string filename;

        try
        {
            if (!String.IsNullOrEmpty(imagePath))
            {
                filename = imagePath;
                if (!httpService.Legacy_AlwaysDownloadFrom(filename))
                {
                    FileInfo fi = new FileInfo(filename);
                    if (fi.Exists)
                    {
                        return await fi.FullName.ImageFromUri(httpService);
                    }
                }
            }
            if (!String.IsNullOrEmpty(imageUrl))
            {
                return await httpService.GetImageAsync(imageUrl);
            }
        }
        catch
        {
        }
        return null;
    }

    async static public Task<string> GetImagePathAsync(this IHttpService httpService,
                                                    string imagePath, string imageUrl,
                                                    string outputPath = null)
    {
        string filename;

        try
        {
            if (!String.IsNullOrEmpty(imagePath))
            {
                filename = imagePath;
                if (!httpService.Legacy_AlwaysDownloadFrom(filename))
                {
                    FileInfo fi = new FileInfo(filename);
                    if (fi.Exists)
                    {
                        return fi.FullName;
                    }
                }
            }
            // never reuse an existing file in the output folder by a name derived from the (remote) url:
            // the merger deletes downloaded images afterwards, so always download to a new unique file
            if (imageUrl != "")
            {
                var stream = new MemoryStream(await httpService.GetDataAsync(imageUrl));
                filename = Path.Combine(outputPath, $"dl_{Guid.NewGuid():N}{SafeImageExtension(imageUrl)}");

                await stream.SaveOrUpload(filename);
                return filename;
            }
        }
        catch /*(Exception ex)*/
        {

        }

        return String.Empty;
    }

    private static string SafeImageExtension(string imageUrl)
    {
        string ext = Path.GetExtension(imageUrl.FileTitleFromUriString())?.ToLowerInvariant();

        return ext is ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".tif" or ".tiff" or ".webp"
            ? ext
            : ".png";
    }
}
