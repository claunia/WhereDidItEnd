//
// IconHelper.cs
//
// Author:
//       Natalia Portillo <claunia@claunia.com>
//
// Copyright (c) 2017-2018 Copyright © Claunia.com
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.

using ImageMagick;

namespace WhereDidItEnd.Plugins.Executables.BeOS;

public static class IconHelper
{
    /// <summary>
    ///     Extracts and converts BeOS icons from a resource block collection
    /// </summary>
    public static (byte[]? thumbnail, byte[]? icon) ExtractIconsFromResources(IEnumerable<ResourceTypeBlock> resources)
    {
        byte[]? largeIcon = null;
        byte[]? miniIcon  = null;

        foreach(ResourceTypeBlock block in resources)
        {
            if(block.Resources == null || block.Resources.Length == 0) continue;

            switch(block.Type)
            {
                case Consts.B_LARGE_ICON_TYPE:
                    largeIcon = ConvertBeOsIconToPng(block.Resources[0].Data, block.Type);

                    break;
                case Consts.B_MINI_ICON_TYPE:
                    miniIcon = ConvertBeOsIconToPng(block.Resources[0].Data, block.Type);

                    break;
            }
        }

        // Return: thumbnail (large icon), icon (mini icon or large icon)
        byte[]? thumbnail = largeIcon ?? miniIcon;
        byte[]? icon      = miniIcon  ?? largeIcon;

        return (thumbnail, icon);
    }

    /// <summary>
    ///     Converts BeOS icon data to PNG format
    /// </summary>
    public static byte[]? ConvertBeOsIconToPng(byte[]? iconData, string type)
    {
        if(iconData == null || iconData.Length == 0) return null;

        try
        {
            // Handle PNG format directly
            if(type == Consts.B_PNG_FORMAT) return ValidatePng(iconData) ? iconData : null;

            // Handle palette-indexed BeOS icons (large and mini)
            if(type != Consts.B_LARGE_ICON_TYPE && type != Consts.B_MINI_ICON_TYPE) return null;

            int size         = type == Consts.B_LARGE_ICON_TYPE ? 32 : 16;
            int expectedSize = size * size;

            if(iconData.Length < expectedSize) return null;

            return ConvertPaletteIcon(iconData, size);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    ///     Validates PNG format by checking magic bytes
    /// </summary>
    public static bool ValidatePng(byte[] data) => data.Length > 4     &&
                                                   data[0]     == 0x89 &&
                                                   data[1]     == 0x50 &&
                                                   data[2]     == 0x4E &&
                                                   data[3]     == 0x47;

    /// <summary>
    ///     Converts palette-indexed BeOS icon data to PNG using the BeOS system palette
    /// </summary>
    public static byte[]? ConvertPaletteIcon(byte[] iconData, int size)
    {
        try
        {
            // Create ARGB pixel data from palette indices
            var argbData = new byte[size * size * 4];

            for(var i = 0; i < size * size; i++)
            {
                byte paletteIndex                                                = iconData[i];
                if(paletteIndex >= Consts.ArgbSystemPalette.Length) paletteIndex = 0;

                uint argb = Consts.ArgbSystemPalette[paletteIndex];

                // Write ARGB bytes (little-endian format for ImageMagick)
                argbData[i * 4]     = (byte)(argb >> 24 & 0xFF); // A
                argbData[i * 4 + 1] = (byte)(argb >> 16 & 0xFF); // R
                argbData[i * 4 + 2] = (byte)(argb >> 8  & 0xFF); // G
                argbData[i * 4 + 3] = (byte)(argb       & 0xFF); // B
            }

            // Create image from pixel data
            using(var image = new MagickImage(argbData, (uint)size, (uint)size))
            {
                image.Format = MagickFormat.Png;

                return image.ToByteArray();
            }
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    ///     Loads default BeOS icons from the Assets folder as a fallback
    /// </summary>
    public static async Task<(byte[]? thumbnail, byte[]? icon)> LoadBeOsFallbackIconsAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            return await Task.Run(() =>
                                  {
                                      try
                                      {
                                          string assemblyPath =
                                              Path.GetDirectoryName(typeof(IconHelper).Assembly.Location) ?? "";

                                          string iconPath =
                                              Path.Combine(assemblyPath, "Assets", "icons", "be.png");

                                          string thumbnailPath =
                                              Path.Combine(assemblyPath, "Assets", "thumbnails", "be.png");

                                          byte[]? icon =
                                              File.Exists(iconPath) ? File.ReadAllBytes(iconPath) : null;

                                          byte[]? thumbnail =
                                              File.Exists(thumbnailPath) ? File.ReadAllBytes(thumbnailPath) : null;

                                          return (thumbnail, icon);
                                      }
                                      catch
                                      {
                                          return (null, null);
                                      }
                                  },
                                  cancellationToken);
        }
        catch
        {
            return (null, null);
        }
    }
}