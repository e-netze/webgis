namespace E.Standard.WebGIS.Core.Extensions;

static public class ImageFormatExtensions
{
    /// <summary>
    /// Detects the mime type of a raster image (jpeg, png, gif, webp) by its magic bytes.
    /// Returns null for any other content (e.g. svg, which is intentionally not supported).
    /// </summary>
    static public string DetectRasterImageMimeType(this byte[] data)
    {
        if (data == null || data.Length < 12)
        {
            return null;
        }

        if (data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47 &&
            data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A)
        {
            return "image/png";
        }

        if (data[0] == 'G' && data[1] == 'I' && data[2] == 'F' && data[3] == '8')
        {
            return "image/gif";
        }

        if (data[0] == 'R' && data[1] == 'I' && data[2] == 'F' && data[3] == 'F' &&
            data[8] == 'W' && data[9] == 'E' && data[10] == 'B' && data[11] == 'P')
        {
            return "image/webp";
        }

        return null;
    }
}
