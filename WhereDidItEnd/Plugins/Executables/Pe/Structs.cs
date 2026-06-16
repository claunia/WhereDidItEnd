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
using WhereDidItEnd.Plugins.Executables.Coff;

namespace WhereDidItEnd.Plugins.Executables.Pe
{
    public partial class PE
    {
        [StructLayout(LayoutKind.Sequential)]
        struct PEHeader
        {
            public uint signature;
            public COFF.COFFHeader coff;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct WindowsHeader
        {
            public uint imageBase;
            public uint sectionAlignment;
            public uint fileAlignment;
            public ushort majorOperatingSystemVersion;
            public ushort minorOperatingSystemVersion;
            public ushort majorImageVersion;
            public ushort minorImageVersion;
            public ushort majorSubsystemVersion;
            public ushort minorSubsystemVersion;
            public uint win32VersionValue;
            public uint sizeOfImage;
            public uint sizeOfHeaders;
            public uint checksum;
            public Subsystems subsystem;
            public DllCharacteristics dllCharacteristics;
            public uint sizeOfStackReserve;
            public uint sizeOfStackCommit;
            public uint sizeOfHeapReserve;
            public uint sizeOfHeapCommit;
            public uint loaderFlags;
            public uint numberOfRvaAndSizes;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct WindowsHeader64
        {
            public ulong imageBase;
            public uint sectionAlignment;
            public uint fileAlignment;
            public ushort majorOperatingSystemVersion;
            public ushort minorOperatingSystemVersion;
            public ushort majorImageVersion;
            public ushort minorImageVersion;
            public ushort majorSubsystemVersion;
            public ushort minorSubsystemVersion;
            public uint win32VersionValue;
            public uint sizeOfImage;
            public uint sizeOfHeaders;
            public uint checksum;
            public Subsystems subsystem;
            public DllCharacteristics dllCharacteristics;
            public ulong sizeOfStackReserve;
            public ulong sizeOfStackCommit;
            public ulong sizeOfHeapReserve;
            public ulong sizeOfHeapCommit;
            public uint loaderFlags;
            public uint numberOfRvaAndSizes;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ImageDataDirectory
        {
            public uint rva;
            public uint size;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct DebugDirectory
        {
            public uint characteristics;
            public uint timeDateStamp;
            public ushort majorVersion;
            public ushort minorVersion;
            public DebugTypes type;
            public uint sizeOfData;
            public uint addressOfRawData;
            public uint pointerToRawData;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ResourceDirectoryTable
        {
            public uint characteristics;
            public uint timeDateStamp;
            public ushort majorVersion;
            public ushort minorVersion;
            public ushort nameEntries;
            public ushort idEntries;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ResourceDirectoryEntries
        {
            public uint nameOrID;
            public uint rva;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ResourceDataEntry
        {
            public uint rva;
            public uint size;
            public uint codepage;
            public uint reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ExportDirectoryTable
        {
            public uint exportFlags;
            public uint timestamp;
            public ushort majorVersion;
            public ushort minorVersion;
            public uint nameRva;
            public uint ordinalBase;
            public uint addressTableEntries;
            public uint numberOfNamePointers;
            public uint exportAddressTableRva;
            public uint namePointerRva;
            public uint ordinalTableRva;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ImportDirectoryTable
        {
            public uint importLookupTableRva;
            public uint timestamp;
            public uint forwardedChain;
            public uint nameRva;
            public uint importAddressTableRva;
        }

        public class ResourceNode
        {
            public ResourceNode[] children;
            public byte[]         data;
            public uint           id;
            public int            level;
            public string         name;
        }

        class VersionNode
        {
            public VersionNode[] children;
            public byte[]        rgbData;
            public string        szName;
            public ushort        wLength;
            public ushort        wType;
            public ushort        wValueLength;
        }
    }
}
