//
// Info.cs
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
    public string Information
    {
        get
        {
            var info = new List<string>();

            if(!string.IsNullOrEmpty(ModuleName)) info.Add($"Module name: {ModuleName}");

            if(!string.IsNullOrEmpty(ModuleDescription)) info.Add($"Module description: {ModuleDescription}");

            info.Add($"Target OS: {RequiredOperatingSystem.Name}");

            string cpuType = Header.cpu_type switch
                             {
                                 (ushort)CpuType.I286             => "Intel i286",
                                 (ushort)CpuType.I386             => "Intel i386",
                                 (ushort)CpuType.I486             => "Intel i486",
                                 (ushort)CpuType.I586             => "Intel i586",
                                 (ushort)CpuType.I860_N10         => "Intel i860 (N10)",
                                 (ushort)CpuType.I860_N11         => "Intel i860 (N11)",
                                 (ushort)CpuType.MIPS_R2000_R3000 => "MIPS R2000/R3000",
                                 (ushort)CpuType.MIPS_R6000       => "MIPS R6000",
                                 (ushort)CpuType.MIPS_R4000       => "MIPS R4000",
                                 _                                => $"Unknown CPU {Header.cpu_type:X04}"
                             };

            info.Add($"CPU: {cpuType}");

            var modType = (ModuleType)(Header.module_flags & 0x38000);

            string typeStr = modType switch
                             {
                                 ModuleType.Dll   => "DLL",
                                 ModuleType.PmDll => "PM DLL",
                                 ModuleType.Pdd   => "Physical Device Driver",
                                 ModuleType.Vdd   => "Virtual Device Driver",
                                 ModuleType.Dld   => "Device Load Driver",
                                 _                => "Executable"
                             };

            info.Add($"Module type: {typeStr}");

            var pm = (PmWindowing)(Header.module_flags & 0x700);

            if(pm != 0)
            {
                string pmStr = pm switch
                               {
                                   PmWindowing.Incompatible => "Incompatible with PM windowing",
                                   PmWindowing.Compatible   => "Compatible with PM windowing",
                                   PmWindowing.UsesApi      => "Uses PM windowing API",
                                   _                        => ""
                               };

                if(!string.IsNullOrEmpty(pmStr)) info.Add(pmStr);
            }

            if(Header.module_version != 0)
                info.Add($"Module version: {Header.module_version >> 16}.{Header.module_version & 0xFFFF}");

            if(!string.IsNullOrEmpty(DosExtender)) info.Add($"DOS extender: {DosExtender}");

            if(Header.imported_modules_count > 0) info.Add($"Imported modules: {Header.imported_modules_count}");

            return string.Join("\n", info);
        }
    }
}