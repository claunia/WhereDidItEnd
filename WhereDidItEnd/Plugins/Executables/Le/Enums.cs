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

namespace WhereDidItEnd.Plugins.Executables.Le;

public partial class LE
{
    public enum CpuType : ushort
    {
        I286             = 0x01,
        I386             = 0x02,
        I486             = 0x03,
        I586             = 0x04,
        I860_N10         = 0x20,
        I860_N11         = 0x21,
        MIPS_R2000_R3000 = 0x40,
        MIPS_R6000       = 0x41,
        MIPS_R4000       = 0x42
    }

    // Module type extracted from flags bits 15-17 (mask 0x38000)
    public enum ModuleType : uint
    {
        Exe   = 0x00000,
        Dll   = 0x08000,
        PmDll = 0x18000,
        Pdd   = 0x20000, // Physical Device Driver
        Vdd   = 0x28000, // Virtual Device Driver
        Dld   = 0x30000
    }

    // Bits 8-10 of flags (mask 0x700)
    public enum PmWindowing : uint
    {
        Incompatible = 0x100,
        Compatible   = 0x200,
        UsesApi      = 0x300 // GUI
    }

    public enum TargetOS : ushort
    {
        OS2        = 0x01,
        Windows    = 0x02,
        DOS4x      = 0x03,
        Windows386 = 0x04
    }
}