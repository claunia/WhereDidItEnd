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

using System.Text;
using WhereDidItEnd.Plugins.Executables.Ne;

namespace WhereDidItEnd.Plugins.Executables.Lx;

public partial class LX
{
    public string Information
    {
        get
        {
            var sb = new StringBuilder();
            sb.AppendLine("Linear eXecutable (LX):");

            if(!string.IsNullOrEmpty(Header.signature.ToString()))
                sb.AppendLine($"\tSignature: {(char)(Header.signature & 0xFF)}{(char)(Header.signature >> 8 & 0xFF)}");

            if(!string.IsNullOrEmpty(ModuleName)) sb.AppendLine($"\tModule name: {ModuleName}");
            if(!string.IsNullOrEmpty(ModuleDescription)) sb.AppendLine($"\tModule description: {ModuleDescription}");

            switch(Header.os_type)
            {
                case TargetOS.OS2:
                    sb.AppendLine("\tOS/2 application");

                    if((Header.module_flags & ModuleFlags.PMIncompatible) != 0 &&
                       (Header.module_flags & ModuleFlags.PMCompatible)   == 0)
                        sb.AppendLine("\tApplication is full screen, unaware of Presentation Manager");
                    else if((Header.module_flags & ModuleFlags.PMIncompatible) == 0 &&
                            (Header.module_flags & ModuleFlags.PMCompatible)   != 0)
                        sb.AppendLine("\tApplication is aware of Presentation Manager, but doesn't use it");
                    else if((Header.module_flags & ModuleFlags.UsesPM) != 0)
                        sb.AppendLine("\tApplication uses Presentation Manager");

                    break;
                case TargetOS.Windows:
                case TargetOS.Win32:
                case TargetOS.Unknown:
                    if(Header.os_type == TargetOS.Win32)
                        sb.AppendLine("\t32-bit Windows application");
                    else
                        sb.AppendLine("\t16-bit Windows application");

                    if((Header.module_flags & ModuleFlags.PMIncompatible) != 0 &&
                       (Header.module_flags & ModuleFlags.PMCompatible)   == 0)
                        sb.AppendLine("\tApplication is full screen, unaware of Windows");
                    else if((Header.module_flags & ModuleFlags.PMIncompatible) == 0 &&
                            (Header.module_flags & ModuleFlags.PMCompatible)   != 0)
                        sb.AppendLine("\tApplication is aware of Windows, but doesn't use it");
                    else if((Header.module_flags & ModuleFlags.UsesPM) != 0)
                        sb.AppendLine("\tApplication uses Windows");

                    break;
                case TargetOS.DOS:
                    sb.AppendLine("\tDOS application");

                    break;
            }

            sb.AppendLine($"\tByte ordering: {(Header.byte_order == 1 ? "Big-endian" : "Little-Endian")}");
            sb.AppendLine($"\tWord ordering: {(Header.word_order == 1 ? "Big-endian" : "Little-Endian")}");
            sb.AppendLine($"\tFormat level: {Header.format_major}.{Header.format_minor}");
            sb.AppendLine($"\tExecutable version: {Header.module_major}.{Header.module_minor}");

            string cpuString = Header.cpu_type switch
                               {
                                   CpuType.I286    => "80286",
                                   CpuType.I386    => "80386",
                                   CpuType.I486    => "80486",
                                   CpuType.Pentium => "Pentium",
                                   CpuType.I860    => "Intel 860",
                                   CpuType.N11     => "Intel N11",
                                   CpuType.MIPS1   => "MIPS I",
                                   CpuType.MIPS2   => "MIPS II",
                                   CpuType.MIPS3   => "MIPS III",
                                   _               => $"Unknown (0x{(ushort)Header.cpu_type:X})"
                               };

            sb.AppendLine($"\tCPU: {cpuString}");

            if((Header.module_flags & ModuleFlags.PerProcessLibrary) != 0)
                sb.AppendLine("\tLibrary should be initialized per-process.");

            if((Header.module_flags & ModuleFlags.PerProcessTermination) != 0)
                sb.AppendLine("\tLibrary should be terminated per-process.");

            if((Header.module_flags & ModuleFlags.InternalFixups) != 0)
                sb.AppendLine("\tInternal fixups have been applied.");

            if((Header.module_flags & ModuleFlags.ExternalFixups) != 0)
                sb.AppendLine("\tExternal fixups have been applied.");

            if((Header.module_flags & ModuleFlags.NotLoadable) != 0)
                sb.AppendLine("\tExecutable is not loadable, it contains errors or is still being linked.");

            if((Header.module_flags & ModuleFlags.VirtualDeviceDriver) != 0)
                sb.AppendLine("\tExecutable is a virtual device driver.");
            else if((Header.module_flags & ModuleFlags.PhysicalDeviceDriver) != 0)
                sb.AppendLine("\tExecutable is a physical device driver.");
            else if((Header.module_flags & ModuleFlags.ProtectedMemoryLibrary) != 0)
                sb.AppendLine("\tExecutable is a protected mode library.");
            else if((Header.module_flags & ModuleFlags.Library) != 0) sb.AppendLine("\tExecutable is a library.");

            sb.AppendLine($"\tThis executable contains {Header.module_pages_no} pages");
            sb.AppendLine($"\tEntry point object: {Header.eip_object}");
            sb.AppendLine($"\tEntry address: 0x{Header.eip:X8}");
            sb.AppendLine($"\tStack pointer object: {Header.esp_object}");
            sb.AppendLine($"\tStack address: 0x{Header.esp:X8}");
            sb.AppendLine($"\tOne page is {Header.page_size} bytes");
            sb.AppendLine($"\tPage offset shift: {Header.page_off_shift}");

            sb.AppendLine($"\tFixup information size: {Header.fixup_size}");
            sb.AppendLine($"\tFixup information checksum: 0x{Header.fixup_checksum:X8}");
            sb.AppendLine($"\tLoader size: {Header.loader_size}");
            sb.AppendLine($"\tLoader checksum: 0x{Header.loader_checksum:X8}");

            sb.AppendLine($"\tObject table: offset {Header.obj_table_off}, {Header.obj_no} entries");
            sb.AppendLine($"\tObject page table: offset {Header.obj_page_table_off}");
            sb.AppendLine($"\tObject iterated pages: offset {Header.obj_iter_pages_off}");
            sb.AppendLine($"\tResource table: offset {Header.resource_table_off}, {Header.resource_entries} entries");
            sb.AppendLine($"\tResident names: offset {Header.resident_names_off}");
            sb.AppendLine($"\tEntry table: offset {Header.entry_table_off}");
            sb.AppendLine($"\tModule format directives: offset {Header.directives_off}, {Header.directives_no} entries");
            sb.AppendLine($"\tFixup page table: offset {Header.fixup_page_table_off}");
            sb.AppendLine($"\tFixup record table: offset {Header.fixup_record_table_off}");
            sb.AppendLine($"\tImport module table: offset {Header.import_module_table_off}, {Header.import_module_entries} entries");
            sb.AppendLine($"\tImport procedure table: offset {Header.import_proc_table_off}");
            sb.AppendLine($"\tPer-page checksum table: offset {Header.perpage_checksum_off}");
            sb.AppendLine($"\tData pages: offset {Header.data_pages_off}");
            sb.AppendLine($"\tPreload pages: {Header.preload_pages_no}");
            sb.AppendLine($"\tNon-resident names: offset {Header.nonresident_name_table_off}, {Header.nonresident_name_table_len} bytes");
            sb.AppendLine($"\tNon-resident names checksum: 0x{Header.nonresident_name_table_checksum:X8}");
            sb.AppendLine($"\tAuto DS object: {Header.auto_ds_obj_no}");
            sb.AppendLine($"\tDebug info: offset {Header.debug_info_off}, {Header.debug_info_len} bytes");
            sb.AppendLine($"\tInstance preload pages: {Header.instance_preload_no}");
            sb.AppendLine($"\tInstance demand pages: {Header.instance_demand_no}");
            sb.AppendLine($"\tHeap size: {Header.heap_size}");

            if(Header.win_res_len > 0)
            {
                sb.AppendLine($"\tWindows resource: offset {Header.win_res_off}, {Header.win_res_len} bytes");
                sb.AppendLine($"\tDevice ID: {Header.device_id}");
                sb.AppendLine($"\tDDK version: {Header.ddk_major}.{Header.ddk_minor}");
            }

            if(!string.IsNullOrEmpty(DosExtender)) sb.AppendLine($"\tDOS extender: {DosExtender}");

            if(ImportedNames != null && ImportedNames.Length > 0)
            {
                sb.AppendLine("\tImported names:");
                foreach(string name in ImportedNames) sb.AppendLine($"\t\t{name}");
            }

            if(ResidentNames != null && ResidentNames.Length > 0)
            {
                sb.AppendLine("\tResident names:");

                foreach(NE.ResidentName name in ResidentNames)
                    sb.AppendLine($"\t\t{name.name} at index {name.entryTableIndex}");
            }

            if(NonResidentNames != null && NonResidentNames.Length > 0)
            {
                sb.AppendLine("\tNon-resident names:");

                foreach(NE.ResidentName name in NonResidentNames)
                    sb.AppendLine($"\t\t{name.name} at index {name.entryTableIndex}");
            }

            if(objectTableEntries != null && objectTableEntries.Length > 0)
            {
                sb.AppendLine("\tObjects:");

                for(var i = 0; i < objectTableEntries.Length; i++)
                {
                    sb.AppendLine($"\t\tObject {i + 1}:");
                    sb.AppendLine($"\t\t\tVirtual size: {objectTableEntries[i].VirtualSize}");
                    sb.AppendLine($"\t\t\tRelocation base: 0x{objectTableEntries[i].RelocationBaseAddress:X8}");
                    sb.AppendLine($"\t\t\tFlags: {objectTableEntries[i].ObjectFlags}");
                    sb.AppendLine($"\t\t\tPage table index: {objectTableEntries[i].PageTableIndex}");
                    sb.AppendLine($"\t\t\tPages: {objectTableEntries[i].PageTableEntries}");
                }
            }

            if(objectPageTableEntries != null && objectPageTableEntries.Length > 0)
            {
                sb.AppendLine("\tPages:");

                for(var i = 0; i < objectPageTableEntries.Length; i++)
                {
                    sb.AppendLine($"\t\tPage {i + 1}:");
                    sb.AppendLine($"\t\t\tFlags: {objectPageTableEntries[i].Flags}");
                    sb.AppendLine($"\t\t\tSize: {objectPageTableEntries[i].DataSize}");
                    sb.AppendLine($"\t\t\tOffset: {objectPageTableEntries[i].PageDataOffset}");
                }
            }

            if(resources != null && resources.Length > 0)
            {
                sb.AppendLine("\tResources:");

                foreach(ResourceTableEntry res in resources)
                    sb.AppendLine($"\t\tType {res.type}, ID {res.id}, {res.size} bytes, object {res.obj_no}, offset {res.offset}");
            }

            return sb.ToString();
        }
    }
}