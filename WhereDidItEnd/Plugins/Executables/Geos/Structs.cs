//
// Structs.cs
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

namespace WhereDidItEnd.Plugins.Executables.Geos;

public partial class Geos
{
    [StructLayout(LayoutKind.Sequential)]
    struct Token
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = GEOS_TOKENLEN)]
        public byte[] str;
        public ManufacturerId manufacturer;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Protocol
    {
        public ushort major;
        public ushort minor;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Release
    {
        public ushort major;
        public ushort minor;
        public ushort change;
        public ushort engineering;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct GeodeHeader
    {
        public uint magic;
        public FileType type;
        public ushort flags;
        public Release release;
        public Protocol protocol;
        public Token token;
        public Token creator;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = GEOS_LONGNAME)]
        public byte[] name;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = GEOS_INFO)]
        public byte[] info;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 24)]
        public byte[] copyright;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct ApplicationHeader
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public byte[] unknown;
        public Attributes _attr;
        public ApplicationType _type;
        public Protocol kernel_protocol;
        public ushort _numseg;
        public ushort _numlib;
        public ushort _numexp;
        public ushort stack_size;
        public ushort app_off;
        public ushort app_seg;
        public ushort tokenres_item;
        public ushort tokenres_segment;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public byte[] unknown2;
        public Attributes attributes;
        public ApplicationType type;
        public Release release;
        public Protocol protocol;
        public ushort crc;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = GEOS_FNAME)]
        public byte[] name;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = GEOS_FEXT)]
        public byte[] extension;
        public Token token;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public byte[] unknown3;
        public ushort entry_off;
        public ushort entry_seg;
        public ushort init_off;
        public ushort init_seg;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public byte[] unknown4;
        public ushort exports;
        public ushort imports;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public byte[] unknown5;
        public ushort segments;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
        public byte[] unknown6;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct GeodeHeaderV2
    {
        public uint magic;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = GEOS_LONGNAME)]
        public byte[] name;
        public FileType2 type;
        public ushort flags;
        public Release release;
        public Protocol protocol;
        public Token token;
        public Token application;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = GEOS_INFO)]
        public byte[] info;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 24)]
        public byte[] copyright;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public byte[] unknown;
        public byte create_date;
        public byte create_time;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public byte[] password;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 44)]
        public byte[] unknown2;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct ApplicationHeaderV2
    {
        public Attributes _attr;
        public ApplicationType _type;
        public Protocol kernel_protocol;
        public ushort _numseg;
        public ushort _numlib;
        public ushort _numexp;
        public ushort stack_size;
        public ushort app_off;
        public ushort app_seg;
        public ushort tokenres_item;
        public ushort tokenres_segment;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public byte[] unknown;
        public Attributes attributes;
        public ApplicationType type;
        public Release release;
        public Protocol protocol;
        public ushort crc;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = GEOS_FNAME)]
        public byte[] name;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = GEOS_FEXT)]
        public byte[] extension;
        public Token token;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public byte[] unknown2;
        public ushort entry_off;
        public ushort entry_seg;
        public ushort init_off;
        public ushort init_seg;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public byte[] unknown3;
        public ushort exports;
        public ushort imports;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public byte[] unknown4;
        public ushort segments;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
        public byte[] unknown5;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Export
    {
        public ushort offset;
        public ushort segment;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Import
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = GEOS_FNAME)]
        public byte[] name;
        public Attributes attributes;
        public Protocol protocol;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct SegmentDescriptor
    {
        public ushort length;
        public uint offset;
        public ushort relocs_length;
        public SegmentFlags flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct LMemBlockHeader
    {
        public ushort handle;
        public ushort offset;
        public ushort flags;
        public ushort lmemType;
        public ushort blockSize;
        public ushort nHandles;
        public ushort freeList;
        public ushort totalFree;
    }

    struct VisMonikerListEntry
    {
#pragma warning disable CS0649
        public ushort vmle_type;
        public uint vmle_moniker; // optr: high word = block, low word = chunk handle
#pragma warning restore CS0649
    }

    struct Bitmap
    {
        public ushort width;
        public ushort height;
        public byte compact;
        public byte type;
    }
}
