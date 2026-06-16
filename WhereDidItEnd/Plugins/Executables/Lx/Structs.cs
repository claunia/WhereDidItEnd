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
using WhereDidItEnd.Plugins.Executables.Ne;

namespace WhereDidItEnd.Plugins.Executables.Lx;

public partial class LX
{
    [StructLayout(LayoutKind.Sequential)]
    public struct LXHeader
    {
        public ushort      signature;
        public byte        byte_order;
        public byte        word_order;
        public ushort      format_minor;
        public ushort      format_major;
        public CpuType     cpu_type;
        public TargetOS    os_type;
        public ushort      module_minor;
        public ushort      module_major;
        public ModuleFlags module_flags;
        public uint        module_pages_no;
        public uint        eip_object;
        public uint        eip;
        public uint        esp_object;
        public uint        esp;
        public uint        page_size;
        public uint        page_off_shift;
        public uint        fixup_size;
        public uint        fixup_checksum;
        public uint        loader_size;
        public uint        loader_checksum;
        public uint        obj_table_off;
        public uint        obj_no;
        public uint        obj_page_table_off;
        public uint        obj_iter_pages_off;
        public uint        resource_table_off;
        public uint        resource_entries;
        public ushort      resident_names_off;
        public uint        entry_table_off;
        public uint        directives_off;
        public uint        directives_no;
        public uint        fixup_page_table_off;
        public uint        fixup_record_table_off;
        public uint        import_module_table_off;
        public uint        import_module_entries;
        public uint        import_proc_table_off;
        public uint        perpage_checksum_off;
        public uint        data_pages_off;
        public uint        preload_pages_no;
        public uint        nonresident_name_table_off;
        public uint        nonresident_name_table_len;
        public uint        nonresident_name_table_checksum;
        public uint        auto_ds_obj_no;
        public uint        debug_info_off;
        public uint        debug_info_len;
        public uint        instance_preload_no;
        public uint        instance_demand_no;
        public uint        heap_size;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 12)]
        public byte[] reserved;
        public uint   win_res_off;
        public uint   win_res_len;
        public ushort device_id;
        public byte   ddk_minor;
        public byte   ddk_major;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    struct ObjectTableEntry
    {
        public uint        VirtualSize;
        public uint        RelocationBaseAddress;
        public ObjectFlags ObjectFlags;
        public uint        PageTableIndex;
        public uint        PageTableEntries;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    struct ObjectPageTableEntry
    {
        public uint                PageDataOffset;
        public ushort              DataSize;
        public PageTableAttributes Flags;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    struct ObjectPageTableEntry16
    {
        public ushort                High;
        public byte                  Low;
        public PageTableAttributes16 Flags;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    struct ResourceTableEntry
    {
        public ResourceTypes type;
        public ushort        id;
        public uint          size;
        public ushort        obj_no;
        public uint          offset;
    }
}