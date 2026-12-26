using System.Runtime.InteropServices;
using ImageMagick;

namespace Buckets;

public static class ImageExport
{
    public static byte[] Encode(int[] pixels, string extension)
    {
        var format = extension.ToLowerInvariant() switch
        {
            ".png" => MagickFormat.Png,
            ".jpg" or ".jpeg" => MagickFormat.Jpeg,
            ".bmp" => MagickFormat.Bmp,
            ".gif" => MagickFormat.Gif,
            _ => throw new ArgumentException("Choose a PNG, JPEG, BMP or GIF extension.")
        };
        var settings = new PixelReadSettings(HashMatrix.Side, HashMatrix.Side, StorageType.Char, "BGRA");
        using var image = new MagickImage();
        image.ReadPixels(MemoryMarshal.AsBytes(pixels.AsSpan()).ToArray(), settings);
        return image.ToByteArray(format);
    }
}
