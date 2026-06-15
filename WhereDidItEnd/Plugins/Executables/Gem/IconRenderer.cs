//
// IconRenderer.cs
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

using System;
using ImageMagick;

namespace WhereDidItEnd.Plugins.Executables.Gem;

internal static class IconRenderer
{
    internal static byte[]? RenderIconToPng(GEM.Icon icon, int planes = 1)
    {
        if(icon?.Data == null || icon.Width == 0 || icon.Height == 0) return null;

        try
        {
            int[] pixels = GEM.PlaneToRaster(icon.Data, icon.Mask, (int)icon.Width, (int)icon.Height, planes);
            if(pixels == null || pixels.Length == 0) return null;

            byte[] bgra = new byte[pixels.Length * 4];
            for(int i = 0; i < pixels.Length; i++)
            {
                int argb                  = pixels[i];
                bgra[i * 4]               = (byte)(argb       & 0xFF);
                bgra[i * 4 + 1]           = (byte)((argb >> 8) & 0xFF);
                bgra[i * 4 + 2]           = (byte)((argb >> 16) & 0xFF);
                bgra[i * 4 + 3]           = (byte)((argb >> 24) & 0xFF);
            }

            using var image = new MagickImage(bgra, new PixelReadSettings((uint)icon.Width, (uint)icon.Height,
                                                                           StorageType.Char, "BGRA"));
            image.Format = MagickFormat.Png;
            return image.ToByteArray();
        }
        catch
        {
            return null;
        }
    }

    internal static byte[]? RenderColorIconToPng(GEM.ColorIcon colorIcon)
    {
        if(colorIcon == null) return null;

        if(colorIcon.Color is {Length: > 0})
        {
            GEM.ColorIconPlane bestPlane = colorIcon.Color[0];
            foreach(var plane in colorIcon.Color)
            {
                if(plane?.Planes > bestPlane.Planes) bestPlane = plane;
            }

            if(bestPlane != null)
            {
                try
                {
                    int[] pixels = GEM.PlaneToRaster(bestPlane.Data, bestPlane.Mask,
                                                     (int)colorIcon.Monochrome.Width,
                                                     (int)colorIcon.Monochrome.Height, bestPlane.Planes);
                    if(pixels == null || pixels.Length == 0) return null;

                    byte[] bgra = new byte[pixels.Length * 4];
                    for(int i = 0; i < pixels.Length; i++)
                    {
                        int argb                  = pixels[i];
                        bgra[i * 4]               = (byte)(argb       & 0xFF);
                        bgra[i * 4 + 1]           = (byte)((argb >> 8) & 0xFF);
                        bgra[i * 4 + 2]           = (byte)((argb >> 16) & 0xFF);
                        bgra[i * 4 + 3]           = (byte)((argb >> 24) & 0xFF);
                    }

                    using var image = new MagickImage(bgra, new PixelReadSettings((uint)colorIcon.Monochrome.Width,
                                                                                   (uint)colorIcon.Monochrome.Height,
                                                                                   StorageType.Char, "BGRA"));
                    image.Format = MagickFormat.Png;
                    return image.ToByteArray();
                }
                catch
                {
                    return null;
                }
            }
        }

        return RenderIconToPng(colorIcon.Monochrome, 1);
    }
}
