//
// Os2IconHelper.cs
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

using System.Runtime.InteropServices;
using WhereDidItEnd.Plugins.Executables.Windows;

namespace WhereDidItEnd.Plugins.Executables.Ne;

static class Os2IconHelper
{
    public static (byte[] thumbnail, byte[] icon) ExtractIcons(NE.ResourceTable resources)
    {
        if(resources.types == null || resources.types.Length == 0) return (null, null);

        NE.ResourceType rtPointer = resources.types.FirstOrDefault(r => r.name == "RT_POINTER");

        if(rtPointer.name == null || rtPointer.resources == null || rtPointer.resources.Length == 0)
            return (null, null);

        byte[] bestIcon = null;
        var    bestSize = 0;

        foreach(NE.Resource resource in rtPointer.resources)
        {
            if(resource.data == null || resource.data.Length == 0) continue;

            byte[] iconData = DecodeOs2Icon(resource.data);

            if(iconData == null) continue;

            int size = ExtractDimensionFromDib(resource.data);

            if(size > bestSize)
            {
                bestSize = size;
                bestIcon = iconData;
            }
        }

        if(bestIcon == null) return (null, null);

        byte[] thumbnail = IconHelper.ResizePng(bestIcon, 32);

        return (thumbnail, bestIcon);
    }

    static byte[] DecodeOs2Icon(byte[] dibData)
    {
        if(dibData.Length < Marshal.SizeOf(typeof(IconHelper.BitmapInfoHeader))) return null;

        IntPtr ptr = Marshal.AllocHGlobal(dibData.Length);

        try
        {
            Marshal.Copy(dibData, 0, ptr, dibData.Length);
            var header = (IconHelper.BitmapInfoHeader)Marshal.PtrToStructure(ptr, typeof(IconHelper.BitmapInfoHeader));

            int width          = Math.Abs(header.biWidth);
            int height         = Math.Abs(header.biHeight)             / 2;
            int stride         = (width * header.biBitCount + 31) / 32 * 4;
            var colorTableSize = 0;

            if(header.biBitCount <= 8) colorTableSize = (int)Math.Max(header.biClrUsed, 1 << header.biBitCount) * 4;

            if((int)header.biSize + colorTableSize > dibData.Length) return null;

            var colors = new byte[width * height * 4];

            switch(header.biBitCount)
            {
                case 4:
                    DecodeOs24bpp(dibData, colors, width, height, stride, (int)header.biSize, colorTableSize);

                    break;
                case 8:
                    DecodeOs28bpp(dibData, colors, width, height, stride, (int)header.biSize, colorTableSize);

                    break;
                case 1:
                    DecodeOs21bpp(dibData, colors, width, height, stride, (int)header.biSize, colorTableSize);

                    break;
                default:
                    return null;
            }

            int andMaskStride = (width + 31) / 32 * 4;
            int dataOffset    = (int)header.biSize + colorTableSize;
            int andMaskOffset = dataOffset         + stride * height;
            ApplyOs2AndMask(dibData, colors, width, height, andMaskOffset, andMaskStride);

            return IconHelper.ConvertArgbToPng(colors, width, height);
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    static void DecodeOs24bpp(byte[] dibData, byte[] argb, int width, int height, int stride, int paletteOffset,
                              int    paletteSize)
    {
        for(var y = 0; y < height; y++)
        {
            int srcOffset = paletteOffset + paletteSize + (height - 1 - y) * stride;
            int dstOffset = y * width * 4;

            for(var x = 0; x < width; x++)
            {
                if(srcOffset >= dibData.Length) break;

                var nibble    = (byte)((x & 1) == 0 ? dibData[srcOffset] >> 4 & 0x0F : dibData[srcOffset] & 0x0F);
                int palOffset = paletteOffset + nibble * 4;

                if(palOffset + 3 < dibData.Length)
                {
                    argb[dstOffset + 0] = dibData[palOffset + 2];
                    argb[dstOffset + 1] = dibData[palOffset + 1];
                    argb[dstOffset + 2] = dibData[palOffset + 0];
                    argb[dstOffset + 3] = 255;
                }

                dstOffset += 4;

                if((x & 1) == 1) srcOffset++;
            }
        }
    }

    static void DecodeOs28bpp(byte[] dibData, byte[] argb, int width, int height, int stride, int paletteOffset,
                              int    paletteSize)
    {
        int dataOffset = paletteOffset + paletteSize;

        for(var y = 0; y < height; y++)
        {
            int srcOffset = dataOffset + (height - 1 - y) * stride;
            int dstOffset = y * width * 4;

            for(var x = 0; x < width && srcOffset < dibData.Length; x++)
            {
                byte index     = dibData[srcOffset];
                int  palOffset = paletteOffset + index * 4;

                if(palOffset + 3 < dibData.Length)
                {
                    argb[dstOffset + 0] = dibData[palOffset + 2];
                    argb[dstOffset + 1] = dibData[palOffset + 1];
                    argb[dstOffset + 2] = dibData[palOffset + 0];
                    argb[dstOffset + 3] = 255;
                }

                srcOffset++;
                dstOffset += 4;
            }
        }
    }

    static void DecodeOs21bpp(byte[] dibData, byte[] argb, int width, int height, int stride, int paletteOffset,
                              int    paletteSize)
    {
        int dataOffset = paletteOffset + paletteSize;

        for(var y = 0; y < height; y++)
        {
            int srcOffset = dataOffset + (height - 1 - y) * stride;
            int dstOffset = y * width * 4;

            for(var x = 0; x < width; x++)
            {
                if(srcOffset >= dibData.Length) break;

                var bit       = (byte)((dibData[srcOffset] >> 7 - (x & 7) & 1) == 1 ? 1 : 0);
                int palOffset = paletteOffset + bit * 4;

                if(palOffset + 3 < dibData.Length)
                {
                    argb[dstOffset + 0] = dibData[palOffset + 2];
                    argb[dstOffset + 1] = dibData[palOffset + 1];
                    argb[dstOffset + 2] = dibData[palOffset + 0];
                    argb[dstOffset + 3] = 255;
                }

                dstOffset += 4;

                if((x & 7) == 7) srcOffset++;
            }
        }
    }

    static void ApplyOs2AndMask(byte[] dibData, byte[] argb, int width, int height, int maskOffset, int maskStride)
    {
        for(var y = 0; y < height && maskOffset < dibData.Length; y++)
        {
            int srcOffset = maskOffset + (height - 1 - y) * maskStride;
            int dstOffset = y * width * 4;

            for(var x = 0; x < width; x++)
            {
                if(srcOffset >= dibData.Length) break;

                var bit = (byte)((dibData[srcOffset] >> 7 - (x & 7) & 1) == 1 ? 0 : 255);
                argb[dstOffset + 3] = bit;

                dstOffset += 4;

                if((x & 7) == 7) srcOffset++;
            }
        }
    }

    static int ExtractDimensionFromDib(byte[] dibData)
    {
        if(dibData.Length < Marshal.SizeOf(typeof(IconHelper.BitmapInfoHeader))) return 0;

        IntPtr ptr = Marshal.AllocHGlobal(dibData.Length);

        try
        {
            Marshal.Copy(dibData, 0, ptr, dibData.Length);
            var header = (IconHelper.BitmapInfoHeader)Marshal.PtrToStructure(ptr, typeof(IconHelper.BitmapInfoHeader));
            int width  = Math.Abs(header.biWidth);
            int height = Math.Abs(header.biHeight) / 2;

            return width * height;
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }
}