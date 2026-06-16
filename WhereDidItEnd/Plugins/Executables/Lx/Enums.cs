//
// Enums.cs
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

namespace WhereDidItEnd.Plugins.Executables.Lx;

public partial class LX
{
    public enum CpuType : ushort
    {
        Unknown = 0,
        I286    = 1,
        I386    = 2,
        I486    = 3,
        Pentium = 4,
        I860    = 0x20,
        N11     = 0x21,
        MIPS1   = 0x40,
        MIPS2   = 0x41,
        MIPS3   = 0x42
    }

    [Flags]
    public enum ModuleFlags : uint
    {
        PerProcessLibrary      = 0x04,
        InternalFixups         = 0x10,
        ExternalFixups         = 0x20,
        PMIncompatible         = 0x100,
        PMCompatible           = 0x200,
        UsesPM                 = 0x300,
        NotLoadable            = 0x2000,
        Library                = 0x8000,
        ProtectedMemoryLibrary = 0x18000,
        PhysicalDeviceDriver   = 0x20000,
        VirtualDeviceDriver    = 0x28000,
        PerProcessTermination  = 0x40000000
    }

    public enum TargetOS : ushort
    {
        Unknown = 0,
        OS2     = 1,
        Windows = 2,
        DOS     = 3,
        Win32   = 4,
        NT      = 0x20,
        Posix   = 0x21
    }

    [Flags]
    enum ObjectFlags
    {
        Readable             = 0x0001,
        Writable             = 0x0002,
        Executable           = 0x0004,
        Resource             = 0x0008,
        Discardable          = 0x0010,
        Shared               = 0x0020,
        Preload              = 0x0040,
        Invalid              = 0x0080,
        Zeroed               = 0x0100,
        Resident             = 0x0200,
        Contiguous           = 0x0300,
        LongLockable         = 0x0400,
        Reserved             = 0x0800,
        Alias1616Required    = 0x1000,
        BigDefaultBitSetting = 0x2000,
        Conforming           = 0x4000,
        Privilege            = 0x8000
    }

    enum PageTableAttributes : ushort
    {
        LegalPhysicalPage = 0,
        IteratedDataPage  = 1,
        Invalid           = 2,
        Zeroed            = 3,
        RangeOfPages      = 4
    }

    enum PageTableAttributes16 : byte
    {
        LegalPhysicalPage = (byte)PageTableAttributes.LegalPhysicalPage,
        IteratedDataPage  = (byte)PageTableAttributes.IteratedDataPage,
        Invalid           = (byte)PageTableAttributes.Invalid,
        Zeroed            = (byte)PageTableAttributes.Zeroed,
        RangeOfPages      = (byte)PageTableAttributes.RangeOfPages
    }
}