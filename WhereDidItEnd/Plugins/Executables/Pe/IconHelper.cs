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

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using ImageMagick;
using WhereDidItEnd.Plugins.Executables.Windows;

namespace WhereDidItEnd.Plugins.Executables.Pe
{
    static class WindowsIconHelper
    {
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
            public byte width;
            public byte height;
            public byte colorCount;
            public byte reserved;
            public ushort planes;
            public ushort bitCount;
            public uint bytesInRes;
            public ushort id;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct BitmapInfoHeader
        {
            public uint biSize;
            public int biWidth;
            public int biHeight;
            public ushort biPlanes;
            public ushort biBitCount;
            public uint biCompression;
            public uint biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public uint biClrUsed;
            public uint biClrImportant;
        }

        public static (byte[] thumbnail, byte[] icon) ExtractIconsFromResources(PE.ResourceNode resourceRoot)
        {
            if(resourceRoot?.children == null)
                return (null, null);

            var rtGroupIcon = resourceRoot.children.FirstOrDefault(r => r.id == (uint)ResourceTypes.RT_GROUP_ICON);
            if(rtGroupIcon?.children == null || rtGroupIcon.children.Length == 0)
                return (null, null);

            var rtIcon = resourceRoot.children.FirstOrDefault(r => r.id == (uint)ResourceTypes.RT_ICON);
            if(rtIcon?.children == null || rtIcon.children.Length == 0)
                return (null, null);

            var bestIcon = FindBestIcon(rtGroupIcon, rtIcon);
            if(bestIcon == null)
                return (null, null);

            byte[] icon      = bestIcon.Value.icon;
            byte[] thumbnail = ResizeIcon(icon, 32);

            return (thumbnail, icon);
        }

        static (byte[] icon, ushort iconId)? FindBestIcon(PE.ResourceNode rtGroupIcon, PE.ResourceNode rtIcon)
        {
            if(rtGroupIcon.children == null || rtGroupIcon.children.Length == 0)
                return null;

            var firstGroupIcon = rtGroupIcon.children[0];
            if(firstGroupIcon.data == null || firstGroupIcon.data.Length < Marshal.SizeOf(typeof(GrpIconDir)))
                return null;

            IntPtr ptr = Marshal.AllocHGlobal(firstGroupIcon.data.Length);
            try
            {
                Marshal.Copy(firstGroupIcon.data, 0, ptr, firstGroupIcon.data.Length);

                GrpIconDir grpDir = (GrpIconDir)Marshal.PtrToStructure(ptr, typeof(GrpIconDir));

                int entrySize = Marshal.SizeOf(typeof(GrpIconDirEntry));
                GrpIconDirEntry bestEntry = default;
                int bestSize = 0;

                for(int i = 0; i < grpDir.count; i++)
                {
                    int offset = Marshal.SizeOf(typeof(GrpIconDir)) + (i * entrySize);
                    if(offset + entrySize > firstGroupIcon.data.Length)
                        break;

                    GrpIconDirEntry entry = (GrpIconDirEntry)Marshal.PtrToStructure(
                        new IntPtr(ptr.ToInt64() + offset), typeof(GrpIconDirEntry));

                    int size = entry.width * entry.height;
                    if(size > bestSize)
                    {
                        bestSize = size;
                        bestEntry = entry;
                    }
                }

                if(bestSize == 0)
                    return null;

                var iconNode = rtIcon.children.FirstOrDefault(c => c.id == bestEntry.id);
                if(iconNode?.data == null)
                    return null;

                byte[] iconData = DecodeDib(iconNode.data);
                return (iconData, bestEntry.id);
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        static byte[] DecodeDib(byte[] dibData)
        {
            if(dibData.Length < Marshal.SizeOf(typeof(BitmapInfoHeader)))
                return null;

            IntPtr ptr = Marshal.AllocHGlobal(dibData.Length);
            try
            {
                Marshal.Copy(dibData, 0, ptr, dibData.Length);
                BitmapInfoHeader header = (BitmapInfoHeader)Marshal.PtrToStructure(ptr, typeof(BitmapInfoHeader));

                int width = Math.Abs(header.biWidth);
                int height = Math.Abs(header.biHeight) / 2;
                int colorTableSize = 0;

                if(header.biBitCount <= 8)
                    colorTableSize = (1 << header.biBitCount) * 4;

                byte[] colors = new byte[width * height * 4];

                int dataOffset = (int)header.biSize + colorTableSize;

                if(header.biBitCount == 32)
                {
                    for(int y = 0; y < height; y++)
                    {
                        int srcOffset = dataOffset + ((height - 1 - y) * width * 4);
                        int dstOffset = y * width * 4;
                        Array.Copy(dibData, srcOffset, colors, dstOffset, width * 4);
                    }
                }
                else
                {
                    return null;
                }

                return ConvertBitmapToPng(colors, width, height);
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        static byte[] ConvertBitmapToPng(byte[] pixelData, int width, int height)
        {
            return null;
        }

        static byte[] ResizeIcon(byte[] iconData, int size)
        {
            return iconData;
        }
    }
}
