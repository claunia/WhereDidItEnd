//
// IconHelper.cs
//
// Copyright © 2017-2026 Natalia Portillo <claunia@claunia.com>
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
using ImageMagick;
using WhereDidItEnd.Plugins.Executables.Pe;

namespace WhereDidItEnd.Plugins.Executables.Windows;

public static class IconHelper
{
    public static byte[]? ExtractIconFromResources(PE.ResourceNode resourceRoot, int iconIndex)
    {
        if(resourceRoot?.children == null) return null;

        PE.ResourceNode? rtGroupIcon =
            resourceRoot.children.FirstOrDefault(r => r.id == (uint)ResourceTypes.RT_GROUP_ICON);

        if(rtGroupIcon?.children == null || rtGroupIcon.children.Length == 0) return null;

        PE.ResourceNode? rtIcon = resourceRoot.children.FirstOrDefault(r => r.id == (uint)ResourceTypes.RT_ICON);

        if(rtIcon?.children == null || rtIcon.children.Length == 0) return null;

        int groupIndex = iconIndex < 0 ? 0 : Math.Min(iconIndex, rtGroupIcon.children.Length - 1);
        PE.ResourceNode? groupIconDirNode = rtGroupIcon.children[groupIndex];

        if(groupIconDirNode?.children == null || groupIconDirNode.children.Length == 0) return null;

        PE.ResourceNode groupIconNode = groupIconDirNode.children[0];

        int headerSize = Marshal.SizeOf(typeof(GrpIconDir));
        int entrySize  = Marshal.SizeOf(typeof(GrpIconDirEntry));

        if(groupIconNode.data == null || groupIconNode.data.Length < headerSize + entrySize) return null;

        IntPtr ptr = Marshal.AllocHGlobal(groupIconNode.data.Length);

        try
        {
            Marshal.Copy(groupIconNode.data, 0, ptr, groupIconNode.data.Length);

            var dir = (GrpIconDir)Marshal.PtrToStructure(ptr, typeof(GrpIconDir));

            if(dir.count == 0) return null;

            // Pick best entry in the selected icon group: highest bit depth, then largest area.
            GrpIconDirEntry best      = default;
            int             bestScore = -1;

            for(var i = 0; i < dir.count; i++)
            {
                var entry =
                    (GrpIconDirEntry)Marshal.PtrToStructure(new IntPtr(ptr.ToInt64() + headerSize + i * entrySize),
                                                            typeof(GrpIconDirEntry));

                int w     = entry.width  == 0 ? 256 : entry.width;
                int h     = entry.height == 0 ? 256 : entry.height;
                int score = entry.bitCount * 10000 + w * h;

                if(score > bestScore)
                {
                    bestScore = score;
                    best      = entry;
                }
            }

            PE.ResourceNode? iconDir = rtIcon.children.FirstOrDefault(c => c.id == best.id);

            if(iconDir?.children == null || iconDir.children.Length == 0) return null;

            PE.ResourceNode? iconNode = iconDir.children[0];

            if(iconNode?.data == null) return null;

            byte[] iconData = DecodeDib(iconNode.data);

            return iconData;
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct GrpIconDir
    {
        public ushort reserved;
        public ushort type;
        public ushort count;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct GrpIconDirEntry
    {
        public byte   width;
        public byte   height;
        public byte   colorCount;
        public byte   reserved;
        public ushort planes;
        public ushort bitCount;
        public uint   bytesInRes;
        public ushort id;
    }

    public static byte[]? DecodeDib(byte[] dibData)
    {
        if(dibData.Length < Marshal.SizeOf(typeof(BitmapInfoHeader))) return null;

        IntPtr ptr = Marshal.AllocHGlobal(dibData.Length);

        try
        {
            Marshal.Copy(dibData, 0, ptr, dibData.Length);
            var header = (BitmapInfoHeader)Marshal.PtrToStructure(ptr, typeof(BitmapInfoHeader));

            int width          = Math.Abs(header.biWidth);
            int height         = Math.Abs(header.biHeight)             / 2;
            int stride         = (width * header.biBitCount + 31) / 32 * 4;
            var colorTableSize = 0;

            if(header.biBitCount <= 8) colorTableSize = (int)Math.Max(header.biClrUsed, 1 << header.biBitCount) * 4;

            if((int)header.biSize + colorTableSize > dibData.Length) return null;

            var colors     = new byte[width * height * 4];
            int dataOffset = (int)header.biSize + colorTableSize;

            switch(header.biBitCount)
            {
                case 32:
                    Decode32bpp(dibData, colors, width, height, stride, dataOffset);

                    break;
                case 24:
                    Decode24bpp(dibData, colors, width, height, stride, dataOffset);

                    break;
                case 8:
                    Decode8bpp(dibData, colors, width, height, stride, dataOffset, (int)header.biSize, colorTableSize);

                    break;
                case 4:
                    Decode4bpp(dibData, colors, width, height, stride, dataOffset, (int)header.biSize, colorTableSize);

                    break;
                case 1:
                    Decode1bpp(dibData, colors, width, height, stride, dataOffset, (int)header.biSize, colorTableSize);

                    break;
                default:
                    return null;
            }

            int andMaskStride = (width + 31)        / 32 * 4;
            int andMaskOffset = dataOffset + stride * height;
            ApplyAndMask(dibData, colors, width, height, andMaskOffset, andMaskStride);

            return ConvertArgbToPng(colors, width, height);
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    static void Decode32bpp(byte[] dibData, byte[] argb, int width, int height, int stride, int dataOffset)
    {
        for(var y = 0; y < height; y++)
        {
            int srcOffset = dataOffset + (height - 1 - y) * stride;
            int dstOffset = y * width * 4;

            for(var x = 0; x < width && srcOffset + 3 < dibData.Length; x++)
            {
                byte b = dibData[srcOffset + 0];
                byte g = dibData[srcOffset + 1];
                byte r = dibData[srcOffset + 2];
                byte a = dibData[srcOffset + 3];

                argb[dstOffset + 0] = r;
                argb[dstOffset + 1] = g;
                argb[dstOffset + 2] = b;
                argb[dstOffset + 3] = a;

                srcOffset += 4;
                dstOffset += 4;
            }
        }
    }

    static void Decode24bpp(byte[] dibData, byte[] argb, int width, int height, int stride, int dataOffset)
    {
        for(var y = 0; y < height; y++)
        {
            int srcOffset = dataOffset + (height - 1 - y) * stride;
            int dstOffset = y * width * 4;

            for(var x = 0; x < width && srcOffset + 2 < dibData.Length; x++)
            {
                byte b = dibData[srcOffset + 0];
                byte g = dibData[srcOffset + 1];
                byte r = dibData[srcOffset + 2];

                argb[dstOffset + 0] = r;
                argb[dstOffset + 1] = g;
                argb[dstOffset + 2] = b;
                argb[dstOffset + 3] = 255;

                srcOffset += 3;
                dstOffset += 4;
            }
        }
    }

    static void Decode8bpp(byte[] dibData,       byte[] argb, int width, int height, int stride, int dataOffset,
                           int    paletteOffset, int    paletteSize)
    {
        int colors = paletteSize / 4;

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

    static void Decode4bpp(byte[] dibData,       byte[] argb, int width, int height, int stride, int dataOffset,
                           int    paletteOffset, int    paletteSize)
    {
        for(var y = 0; y < height; y++)
        {
            int srcOffset = dataOffset + (height - 1 - y) * stride;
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

    static void Decode1bpp(byte[] dibData,       byte[] argb, int width, int height, int stride, int dataOffset,
                           int    paletteOffset, int    paletteSize)
    {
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

    static void ApplyAndMask(byte[] dibData, byte[] argb, int width, int height, int maskOffset, int maskStride)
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

    public static byte[] ConvertArgbToPng(byte[] argbPixels, int width, int height)
    {
        try
        {
            using(var img = new MagickImage(argbPixels,
                                            new MagickReadSettings
                                            {
                                                Width  = (uint)width,
                                                Height = (uint)height,
                                                Format = MagickFormat.Rgba
                                            }))
            {
                using(var ms = new MemoryStream())
                {
                    img.Write(ms, MagickFormat.Png);

                    return ms.ToArray();
                }
            }
        }
        catch
        {
            return null;
        }
    }

    public static byte[]? ResizePng(byte[] pngData, int targetSize)
    {
        try
        {
            using(var img = new MagickImage(pngData))
            {
                img.Resize((uint)targetSize, (uint)targetSize);

                using(var ms = new MemoryStream())
                {
                    img.Write(ms, MagickFormat.Png);

                    return ms.ToArray();
                }
            }
        }
        catch
        {
            return null;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct BitmapInfoHeader
    {
        public uint   biSize;
        public int    biWidth;
        public int    biHeight;
        public ushort biPlanes;
        public ushort biBitCount;
        public uint   biCompression;
        public uint   biSizeImage;
        public int    biXPelsPerMeter;
        public int    biYPelsPerMeter;
        public uint   biClrUsed;
        public uint   biClrImportant;
    }
}
