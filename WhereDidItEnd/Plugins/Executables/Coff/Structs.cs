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

namespace WhereDidItEnd.Plugins.Executables.Coff;

public partial class COFF
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct COFFHeader
    {
        public MachineTypes machine;
        public ushort numberOfSections;
        public uint timeDateStamp;
        public uint pointerToSymbolTable;
        public uint numberOfSymbols;
        public ushort sizeOfOptionalHeader;
        public Characteristics characteristics;
        public OptionalHeader optionalHeader;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct OptionalHeader
    {
        public ushort magic;
        public byte majorLinkerVersion;
        public byte minorLinkerVersion;
        public uint sizeOfCode;
        public uint sizeOfInitializedData;
        public uint sizeOfUninitializedData;
        public uint addressOfEntryPoint;
        public uint baseOfCode;
        public uint baseOfData;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct SectionHeader
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 8)]
        public string name;
        public uint virtualSize;
        public uint virtualAddress;
        public uint sizeOfRawData;
        public uint pointerToRawData;
        public uint pointerToRelocations;
        public uint pointerToLineNumbers;
        public ushort numberOfRelocations;
        public ushort numberOfLineNumbers;
        public SectionFlags characteristics;
    }

    [Flags]
    public enum SectionFlags : uint
    {
        IMAGE_SCN_CNT_CODE               = 0x00000020,
        IMAGE_SCN_CNT_INITIALIZED_DATA   = 0x00000040,
        IMAGE_SCN_CNT_UNINITIALIZED_DATA = 0x00000080,
        IMAGE_SCN_MEM_EXECUTE            = 0x20000000,
        IMAGE_SCN_MEM_READ               = 0x40000000,
        IMAGE_SCN_MEM_WRITE              = 0x80000000,
    }
}
