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

namespace WhereDidItEnd.Plugins.Executables.Le;

public partial class LE
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct LEHeader
    {
        public ushort signature;                 // +00h: 'LE'
        public byte   byte_order;                // +02h: 0=little-endian
        public byte   word_order;                // +03h: 0=little-endian
        public uint   exe_format_level;          // +04h
        public ushort cpu_type;                  // +08h
        public ushort os_type;                   // +0Ah
        public uint   module_version;            // +0Ch
        public uint   module_flags;              // +10h
        public uint   memory_pages;              // +14h
        public uint   init_cs_object;            // +18h
        public uint   init_eip;                  // +1Ch
        public uint   init_ss_object;            // +20h
        public uint   init_esp;                  // +24h
        public uint   page_size;                 // +28h
        public uint   last_page_bytes;           // +2Ch
        public uint   fixup_size;                // +30h
        public uint   fixup_checksum;            // +34h
        public uint   loader_size;               // +38h
        public uint   loader_checksum;           // +3Ch
        public uint   object_table_offset;       // +40h
        public uint   object_count;              // +44h
        public uint   object_page_map_offset;    // +48h
        public uint   object_iter_map_offset;    // +4Ch
        public uint   resource_table_offset;     // +50h
        public uint   resource_count;            // +54h
        public uint   resident_names_offset;     // +58h (relative to LE header)
        public uint   entry_table_offset;        // +5Ch
        public uint   module_directives_offset;  // +60h
        public uint   module_directives_count;   // +64h
        public uint   fixup_page_table_offset;   // +68h
        public uint   fixup_record_table_offset; // +6Ch
        public uint   imported_modules_offset;   // +70h
        public uint   imported_modules_count;    // +74h
        public uint   imported_proc_offset;      // +78h
        public uint   per_page_checksum_offset;  // +7Ch
        public uint   data_pages_offset;         // +80h (from file start)
        public uint   preload_page_count;        // +84h
        public uint   nonresident_names_offset;  // +88h (from file start)
        public uint   nonresident_names_size;    // +8Ch
        public uint   nonresident_checksum;      // +90h
        public uint   auto_data_object;          // +94h
        public uint   debug_info_offset;         // +98h
        public uint   debug_info_size;           // +9Ch
        public uint   preload_instance_pages;    // +A0h
        public uint   demand_instance_pages;     // +A4h
        public uint   extra_heap_allocation;     // +A8h
        public uint   reserved;                  // +ACh
    }

    public struct ResidentName
    {
        public string name;
        public ushort entryTableIndex;
    }
}