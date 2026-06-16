//
// Os2IconHelper.cs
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
using WhereDidItEnd.Plugins.Executables.Windows;

namespace WhereDidItEnd.Plugins.Executables.Ne;

static class Os2IconHelper
{
    // OS/2 bitmap type signatures
    const ushort TYPE_ICON          = 0x4349; // 'IC'
    const ushort TYPE_BITMAP        = 0x4D42; // 'BM'
    const ushort TYPE_POINTER       = 0x5450; // 'PT'
    const ushort TYPE_COLOR_ICON    = 0x4943; // 'CI'
    const ushort TYPE_COLOR_POINTER = 0x5043; // 'CP'
    const ushort TYPE_BITMAP_ARRAY  = 0x4142; // 'BA'

    public static (byte[] thumbnail, byte[] icon) ExtractIcons(NE.ResourceTable resources)
    {
        if(resources.types == null || resources.types.Length == 0) return (null, null);

        NE.ResourceType rtPointer = resources.types.FirstOrDefault(r => r.name == "RT_POINTER");

        if(rtPointer.name == null || rtPointer.resources == null || rtPointer.resources.Length == 0)
            return (null, null);

        // Use the first RT_POINTER resource — that is what the system displays
        foreach(NE.Resource resource in rtPointer.resources)
        {
            if(resource.data == null || resource.data.Length == 0) continue;

            byte[] iconData = DecodeOs2Bitmap(resource.data);

            if(iconData == null) continue;

            byte[] thumbnail = IconHelper.ResizePng(iconData, 32);

            return (thumbnail, iconData);
        }

        return (null, null);
    }

    static byte[] DecodeOs2Bitmap(byte[] data)
    {
        var pos = 0;

        var firstType = BitConverter.ToUInt16(data, 0);

        if(firstType == TYPE_BITMAP_ARRAY)
        {
            // Skip the BitmapArrayHeader (10 bytes: Type ushort, Size uint, Next uint, XDisplay ushort, YDisplay ushort)
            int arrayHeaderSize = Marshal.SizeOf(typeof(BitmapArrayHeader));

            if(data.Length < arrayHeaderSize) return null;

            pos = arrayHeaderSize;
        }

        return DecodeSingleBitmap(data, pos);
    }

    static BitmapInfoHeader ReadHeader(byte[] data, int pos)
    {
        var type         = BitConverter.ToUInt16(data, pos + 0);
        var size         = BitConverter.ToUInt32(data, pos + 2);
        var xHotspot     = BitConverter.ToInt16(data, pos  + 6);
        var yHotspot     = BitConverter.ToInt16(data, pos  + 8);
        var offset       = BitConverter.ToUInt32(data, pos + 10);
        var fix          = BitConverter.ToUInt32(data, pos + 14);
        var x            = BitConverter.ToUInt16(data, pos + 18);
        var y            = BitConverter.ToUInt16(data, pos + 20);
        var planes       = BitConverter.ToUInt16(data, pos + 22);
        var bitsPerPlane = BitConverter.ToUInt16(data, pos + 24);

        return new BitmapInfoHeader
        {
            Type         = type,
            Size         = size,
            XHotspot     = xHotspot,
            YHotspot     = yHotspot,
            Offset       = offset,
            Fix          = fix,
            X            = x,
            Y            = y,
            Planes       = planes,
            BitsPerPlane = bitsPerPlane
        };
    }

    static int[] ReadPalette(byte[] data, int paletteOffset, int count)
    {
        var palette = new int[count];

        for(var i = 0; i < count; i++)
        {
            int o = paletteOffset + i * 3;                               // RGB triplet, 3 bytes each
            palette[i] = data[o + 2] << 16 | data[o + 1] << 8 | data[o]; // 0x00RRGGBB
        }

        return palette;
    }

    static int[] DecodePixels(byte[] data, int pixelOffset, int width, int height, int bitsPerPlane, int[] palette)
    {
        int pixelsPerByte = 8                           / bitsPerPlane;
        int rowBytes      = (width + pixelsPerByte - 1) / pixelsPerByte;
        if(rowBytes % 2 != 0) rowBytes++;

        var pixels = new int[width * height];

        for(var y = 0; y < height; y++)
        {
            int srcRow = pixelOffset + y * rowBytes;
            var x      = 0;

            while(x < width)
            {
                if(srcRow >= data.Length) break;

                byte b = data[srcRow];

                for(int k = 8 - bitsPerPlane; k >= 0; k -= bitsPerPlane)
                {
                    int index = b >> k & (1 << bitsPerPlane) - 1;
                    pixels[y * width                         + x] = palette[index];
                    x++;

                    if(x == width) break;
                }

                srcRow++;
            }
        }

        return pixels;
    }

    static byte[] BuildRgba(int[] imgPixels, int[] maskPixels, int width, int height, int maskPalette0)
    {
        // OS/2 stores rows bottom-up; read in reverse for top-down PNG output.
        var rgba = new byte[width * height * 4];

        for(var y = 0; y < height; y++)
        {
            int rawY = height - 1 - y; // flip Y: bottom-up → top-down

            for(var x = 0; x < width; x++)
            {
                int imgColor = imgPixels[rawY * width + x];
                int alpha    = maskPixels != null ? maskPixels[rawY * width + x] == maskPalette0 ? 255 : 0 : 255;

                int dst = (y * width + x) * 4;
                rgba[dst + 0] = (byte)(imgColor >> 16 & 0xFF); // R
                rgba[dst + 1] = (byte)(imgColor >> 8  & 0xFF); // G
                rgba[dst + 2] = (byte)(imgColor       & 0xFF); // B
                rgba[dst + 3] = (byte)alpha;
            }
        }

        return rgba;
    }

    static byte[] DecodeSingleBitmap(byte[] data, int pos)
    {
        const int HEADER_SIZE = 26; // BitmapInfoHeader is always 26 bytes

        if(pos + HEADER_SIZE > data.Length) return null;

        BitmapInfoHeader hdr = ReadHeader(data, pos);

        if(hdr.Fix != 12 || hdr.Planes != 1 || hdr.BitsPerPlane == 0 || hdr.BitsPerPlane > 8) return null;

        int paletteCount  = 1 << hdr.BitsPerPlane;
        int paletteOffset = pos + HEADER_SIZE;

        if(paletteOffset + paletteCount * 3 > data.Length) return null;

        int[] palette = ReadPalette(data, paletteOffset, paletteCount);

        int width  = hdr.X;
        int height = hdr.Y; // full combined height for IC/PT (image + AND mask stacked)

        switch(hdr.Type)
        {
            case TYPE_ICON:
            case TYPE_POINTER:
            {
                // IC/PT: Y = image_height + mask_height (both equal).
                // First half of pixel data = color image (bottom-up).
                // Second half = AND mask (bottom-up). AND mask palette[0] = opaque.
                int imgHeight = height / 2;

                if((int)hdr.Offset >= data.Length) return null;

                int[] raw       = DecodePixels(data, (int)hdr.Offset, width, height, hdr.BitsPerPlane, palette);
                int[] imgPixels = raw[..(width * imgHeight)];
                int[] mskPixels = raw[(width   * imgHeight)..];

                byte[] rgba = BuildRgba(imgPixels, mskPixels, width, imgHeight, palette[0]);

                return IconHelper.ConvertArgbToPng(rgba, width, imgHeight);
            }

            case TYPE_COLOR_ICON:
            case TYPE_COLOR_POINTER:
            {
                // CI/CP: first bitmap = B&W mask (IC/PT layout, combined height).
                // Immediately after its palette comes the color bitmap header + palette.
                // Color bitmap Offset points to color pixel data.
                // Alpha comes from the AND mask (second half) of the B&W bitmap.
                int bwImgHeight = height / 2;
                int colorHdrPos = paletteOffset + paletteCount * 3;

                if(colorHdrPos + HEADER_SIZE > data.Length) return null;

                BitmapInfoHeader colorHdr = ReadHeader(data, colorHdrPos);

                if(colorHdr.Fix          != 12 ||
                   colorHdr.Planes       != 1  ||
                   colorHdr.BitsPerPlane == 0  ||
                   colorHdr.BitsPerPlane > 8)
                    return null;

                int colorPaletteCount  = 1 << colorHdr.BitsPerPlane;
                int colorPaletteOffset = colorHdrPos + HEADER_SIZE;

                if(colorPaletteOffset + colorPaletteCount * 3 > data.Length) return null;

                int[] colorPalette = ReadPalette(data, colorPaletteOffset, colorPaletteCount);

                if((int)hdr.Offset >= data.Length || (int)colorHdr.Offset >= data.Length) return null;

                // Decode B&W mask (full combined height) to get the AND mask (second half)
                int[] bwRaw   = DecodePixels(data, (int)hdr.Offset, width, height, hdr.BitsPerPlane, palette);
                int[] andMask = bwRaw[(width * bwImgHeight)..];

                // Decode color image (actual icon height)
                int colorH = colorHdr.Y;

                int[] colorPixels = DecodePixels(data,
                                                 (int)colorHdr.Offset,
                                                 width,
                                                 colorH,
                                                 colorHdr.BitsPerPlane,
                                                 colorPalette);

                byte[] rgba = BuildRgba(colorPixels, andMask, width, colorH, palette[0]);

                return IconHelper.ConvertArgbToPng(rgba, width, colorH);
            }

            case TYPE_BITMAP:
            default:
            {
                // Plain bitmap: all pixels opaque, no mask.
                if((int)hdr.Offset >= data.Length) return null;

                int[]  pixels = DecodePixels(data, (int)hdr.Offset, width, height, hdr.BitsPerPlane, palette);
                byte[] rgba   = BuildRgba(pixels, null, width, height, 0);

                return IconHelper.ConvertArgbToPng(rgba, width, height);
            }
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct BitmapArrayHeader
    {
        public ushort Type;
        public uint   Size;
        public uint   Next;
        public ushort XDisplay;
        public ushort YDisplay;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct BitmapInfoHeader
    {
        public ushort Type;
        public uint   Size;
        public short  XHotspot;
        public short  YHotspot;
        public uint   Offset;
        public uint   Fix;
        public ushort X;
        public ushort Y;
        public ushort Planes;
        public ushort BitsPerPlane;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct Rgb
    {
        public byte Blue;
        public byte Green;
        public byte Red;
    }
}