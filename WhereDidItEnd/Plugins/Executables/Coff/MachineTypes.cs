//
// MachineTypes.cs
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

using WhereDidItEnd.Plugins.Executables.Shared;

namespace WhereDidItEnd.Plugins.Executables.Coff;

public partial class COFF
{
    static string MachineTypeToString(MachineTypes machine)
    {
        return machine switch
        {
            MachineTypes.IMAGE_FILE_MACHINE_UNKNOWN => "Any machine",
            MachineTypes.IMAGE_FILE_MACHINE_ALPHA => "Alpha AXP",
            MachineTypes.IMAGE_FILE_MACHINE_ALPHA64 => "Alpha AXP 64-bit.",
            MachineTypes.IMAGE_FILE_MACHINE_AM33 => "Matsushita AM33",
            MachineTypes.IMAGE_FILE_MACHINE_AMD64 => "AMD64 / EM64T",
            MachineTypes.IMAGE_FILE_MACHINE_APOLLO => "Apollo Domain/OS Motorola 68K",
            MachineTypes.IMAGE_FILE_MACHINE_ARM => "ARM little endian",
            MachineTypes.IMAGE_FILE_MACHINE_ARM64 => "ARM64 little endian",
            MachineTypes.IMAGE_FILE_MACHINE_ARMNT => "ARM Thumb-2 little endian",
            MachineTypes.IMAGE_FILE_MACHINE_CLIPPER => "Clipper",
            MachineTypes.IMAGE_FILE_MACHINE_EBC => "EFI byte code",
            MachineTypes.IMAGE_FILE_MACHINE_I386 or MachineTypes.IMAGE_FILE_MACHINE_I386_AIX => "Intel 386 or later processors and compatible processors",
            MachineTypes.IMAGE_FILE_MACHINE_IA64 => "Intel Itanium processor family",
            MachineTypes.IMAGE_FILE_MACHINE_M32R => "Mitsubishi M32R little endian",
            MachineTypes.IMAGE_FILE_MACHINE_M68K or MachineTypes.IMAGE_FILE_MACHINE_M68K_OTHER => "Motorola 68000 series",
            MachineTypes.IMAGE_FILE_MACHINE_MIPS16 => "MIPS16",
            MachineTypes.IMAGE_FILE_MACHINE_MIPSFPU => "MIPS with FPU",
            MachineTypes.IMAGE_FILE_MACHINE_MIPSFPU16 => "MIPS16 with FPU",
            MachineTypes.IMAGE_FILE_MACHINE_POWERPC => "PowerPC little endian",
            MachineTypes.IMAGE_FILE_MACHINE_POWERPCFP => "PowerPC with floating point support",
            MachineTypes.IMAGE_FILE_MACHINE_MIPSEB => "MIPS R3000 or later (big endian)",
            MachineTypes.IMAGE_FILE_MACHINE_R3000 => "MIPS R3000 or later (little endian)",
            MachineTypes.IMAGE_FILE_MACHINE_R4000 => "MIPS R4000 or later (little endian)",
            MachineTypes.IMAGE_FILE_MACHINE_R10000 => "MIPS R10000 or later (little endian)",
            MachineTypes.IMAGE_FILE_MACHINE_RISCV32 => "RISC-V 32-bit address space",
            MachineTypes.IMAGE_FILE_MACHINE_RISCV64 => "RISC-V 64-bit address space",
            MachineTypes.IMAGE_FILE_MACHINE_RISCV128 => "RISC-V 128-bit address space",
            MachineTypes.IMAGE_FILE_MACHINE_SH3 => "Hitachi SH3",
            MachineTypes.IMAGE_FILE_MACHINE_SH3DSP => "Hitachi SH3 DSP",
            MachineTypes.IMAGE_FILE_MACHINE_SH4 => "Hitachi SH4",
            MachineTypes.IMAGE_FILE_MACHINE_SH5 => "Hitachi SH5",
            MachineTypes.IMAGE_FILE_MACHINE_THUMB => "ARM Thumb",
            MachineTypes.IMAGE_FILE_MACHINE_WCEMIPSV2 => "MIPS little-endian WCE v2",
            MachineTypes.IMAGE_FILE_MACHINE_WE32000 => "WE32000 series",
            _ => $"Unknown machine type with code {(ushort)machine}"
        };
    }

    internal static Shared.Architecture MachineTypeToArchitecture(MachineTypes machine)
    {
        return machine switch
        {
            MachineTypes.IMAGE_FILE_MACHINE_ALPHA or MachineTypes.IMAGE_FILE_MACHINE_ALPHA64 => Shared.Architecture.Alpha,
            MachineTypes.IMAGE_FILE_MACHINE_AM33 => Shared.Architecture.Am33,
            MachineTypes.IMAGE_FILE_MACHINE_AMD64 => Shared.Architecture.Amd64,
            MachineTypes.IMAGE_FILE_MACHINE_APOLLO => Shared.Architecture.M68K,
            MachineTypes.IMAGE_FILE_MACHINE_ARM => Shared.Architecture.Arm,
            MachineTypes.IMAGE_FILE_MACHINE_ARM64 => Shared.Architecture.Aarch64,
            MachineTypes.IMAGE_FILE_MACHINE_ARMNT => Shared.Architecture.Thumb2,
            MachineTypes.IMAGE_FILE_MACHINE_EBC => Shared.Architecture.EfiByteCode,
            MachineTypes.IMAGE_FILE_MACHINE_I386 or MachineTypes.IMAGE_FILE_MACHINE_I386_AIX => Shared.Architecture.I386,
            MachineTypes.IMAGE_FILE_MACHINE_IA64 => Shared.Architecture.IA64,
            MachineTypes.IMAGE_FILE_MACHINE_M32R => Shared.Architecture.M32R,
            MachineTypes.IMAGE_FILE_MACHINE_M68K or MachineTypes.IMAGE_FILE_MACHINE_M68K_OTHER => Shared.Architecture.M68K,
            MachineTypes.IMAGE_FILE_MACHINE_MIPS16 or MachineTypes.IMAGE_FILE_MACHINE_MIPSFPU16 => Shared.Architecture.Mips16,
            MachineTypes.IMAGE_FILE_MACHINE_POWERPC or MachineTypes.IMAGE_FILE_MACHINE_POWERPCFP => Shared.Architecture.PowerPc,
            MachineTypes.IMAGE_FILE_MACHINE_MIPSFPU or MachineTypes.IMAGE_FILE_MACHINE_MIPSEB or MachineTypes.IMAGE_FILE_MACHINE_WCEMIPSV2 or MachineTypes.IMAGE_FILE_MACHINE_R3000 => Shared.Architecture.Mips,
            MachineTypes.IMAGE_FILE_MACHINE_R4000 or MachineTypes.IMAGE_FILE_MACHINE_R10000 => Shared.Architecture.Mips3,
            MachineTypes.IMAGE_FILE_MACHINE_RISCV32 or MachineTypes.IMAGE_FILE_MACHINE_RISCV64 or MachineTypes.IMAGE_FILE_MACHINE_RISCV128 => Shared.Architecture.RiscV,
            MachineTypes.IMAGE_FILE_MACHINE_SH3 or MachineTypes.IMAGE_FILE_MACHINE_SH3DSP => Shared.Architecture.Sh3,
            MachineTypes.IMAGE_FILE_MACHINE_SH4 => Shared.Architecture.Sh4,
            MachineTypes.IMAGE_FILE_MACHINE_SH5 => Shared.Architecture.Sh5,
            MachineTypes.IMAGE_FILE_MACHINE_THUMB => Shared.Architecture.Thumb,
            MachineTypes.IMAGE_FILE_MACHINE_CLIPPER => Shared.Architecture.Clipper,
            MachineTypes.IMAGE_FILE_MACHINE_WE32000 => Shared.Architecture.We32000,
            _ => Shared.Architecture.Unknown
        };
    }
}
