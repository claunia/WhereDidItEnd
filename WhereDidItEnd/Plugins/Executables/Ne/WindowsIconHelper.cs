//
// WindowsIconHelper.cs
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

static class WindowsIconHelper
{
    public static (byte[] thumbnail, byte[] icon) ExtractIcons(NE.ResourceTable resources)
    {
        if(resources.types == null || resources.types.Length == 0) return (null, null);

        NE.ResourceType rtGroupIcon = resources.types.FirstOrDefault(r => r.name == "RT_GROUP_ICON");

        if(rtGroupIcon.name == null || rtGroupIcon.resources == null || rtGroupIcon.resources.Length == 0)
            return (null, null);

        NE.ResourceType rtIcon = resources.types.FirstOrDefault(r => r.name == "RT_ICON");

        if(rtIcon.name == null || rtIcon.resources == null || rtIcon.resources.Length == 0) return (null, null);

        (byte[] icon, ushort iconId)? bestIcon = GetFirstIcon(rtGroupIcon, rtIcon);

        if(bestIcon == null) return (null, null);

        byte[] icon      = bestIcon.Value.icon;
        byte[] thumbnail = IconHelper.ResizePng(icon, 32);

        return (thumbnail, icon);
    }

    static (byte[] icon, ushort iconId)? GetFirstIcon(NE.ResourceType rtGroupIcon, NE.ResourceType rtIcon)
    {
        if(rtGroupIcon.resources == null || rtGroupIcon.resources.Length == 0) return null;

        NE.Resource firstGroupIcon = rtGroupIcon.resources[0];

        int headerSize = Marshal.SizeOf(typeof(GrpIconDir));
        int entrySize  = Marshal.SizeOf(typeof(GrpIconDirEntry));

        if(firstGroupIcon.data == null || firstGroupIcon.data.Length < headerSize + entrySize) return null;

        IntPtr ptr = Marshal.AllocHGlobal(firstGroupIcon.data.Length);

        try
        {
            Marshal.Copy(firstGroupIcon.data, 0, ptr, firstGroupIcon.data.Length);

            var dir = (GrpIconDir)Marshal.PtrToStructure(ptr, typeof(GrpIconDir));

            if(dir.count == 0) return null;

            // Pick best entry: highest bit depth, then largest area.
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

            // NE integer resource IDs have 0x8000 set as the integer-ID flag; strip it before comparing.
            NE.Resource iconNode = rtIcon.resources.FirstOrDefault(c => (c.id & 0x7FFF) == best.id);

            if(iconNode.data == null) return null;

            byte[] iconData = IconHelper.DecodeDib(iconNode.data);

            if(iconData == null) return null;

            return (iconData, best.id);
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
}