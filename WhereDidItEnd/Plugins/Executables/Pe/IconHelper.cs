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
using WhereDidItEnd.Plugins.Executables.Windows;

namespace WhereDidItEnd.Plugins.Executables.Pe;

static class WindowsIconHelper
{
    public static (byte[] thumbnail, byte[] icon) ExtractIconsFromResources(PE.ResourceNode resourceRoot)
    {
        if(resourceRoot?.children == null) return (null, null);

        PE.ResourceNode? rtGroupIcon =
            resourceRoot.children.FirstOrDefault(r => r.id == (uint)ResourceTypes.RT_GROUP_ICON);

        if(rtGroupIcon?.children == null || rtGroupIcon.children.Length == 0) return (null, null);

        PE.ResourceNode? rtIcon = resourceRoot.children.FirstOrDefault(r => r.id == (uint)ResourceTypes.RT_ICON);

        if(rtIcon?.children == null || rtIcon.children.Length == 0) return (null, null);

        (byte[] icon, ushort iconId)? bestIcon = GetFirstIcon(rtGroupIcon, rtIcon);

        if(bestIcon == null) return (null, null);

        byte[] icon      = bestIcon.Value.icon;
        byte[] thumbnail = ResizeIcon(icon, 32);

        return (thumbnail, icon);
    }

    static (byte[] icon, ushort iconId)? GetFirstIcon(PE.ResourceNode rtGroupIcon, PE.ResourceNode rtIcon)
    {
        if(rtGroupIcon.children == null || rtGroupIcon.children.Length == 0) return null;

        // Level 2 nodes are name/ID subdirectories; language leaf (level 3) carries the actual data.
        PE.ResourceNode firstGroupIconDir = rtGroupIcon.children[0];

        if(firstGroupIconDir?.children == null || firstGroupIconDir.children.Length == 0) return null;

        PE.ResourceNode firstGroupIcon = firstGroupIconDir.children[0];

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

            // RT_ICON children are name/ID nodes; take first language leaf for the data.
            PE.ResourceNode? iconDir = rtIcon.children.FirstOrDefault(c => c.id == best.id);

            if(iconDir?.children == null || iconDir.children.Length == 0) return null;

            PE.ResourceNode? iconNode = iconDir.children[0];

            if(iconNode?.data == null) return null;

            byte[] iconData = IconHelper.DecodeDib(iconNode.data);

            return (iconData, best.id);
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    static byte[] ResizeIcon(byte[] iconData, int size) => IconHelper.ResizePng(iconData, size) ?? iconData;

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