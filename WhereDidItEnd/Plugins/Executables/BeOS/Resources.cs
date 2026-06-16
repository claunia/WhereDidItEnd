//
// Resources.cs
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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using WhereDidItEnd.Helpers;

namespace WhereDidItEnd.Plugins.Executables.BeOS
{
    public static class Resources
    {
        public static ResourceTypeBlock[]? Decode(byte[] data, bool bigEndian = false)
        {
            return bigEndian ? ResourceEdoced(data) : ResourceDecode(data);
        }

        static ResourceTypeBlock[]? ResourceDecode(byte[] data)
        {
            uint pos = 0;

            byte[] buffer = new byte[Marshal.SizeOf(typeof(ResourcesHeader))];
            if(buffer.Length > data.Length) return null;

            Array.Copy(data, pos, buffer, 0, buffer.Length);
            ResourcesHeader header = BigEndianMarshal.ByteArrayToStructureLittleEndian<ResourcesHeader>(buffer);

            if(header.magic != Consts.RESOURCES_HEADER_MAGIC) return null;

            pos    = header.index_section_offset;
            buffer = new byte[Marshal.SizeOf(typeof(ResourceIndexSectionHeader))];
            if(pos + buffer.Length > data.Length) return null;

            Array.Copy(data, pos, buffer, 0, buffer.Length);
            ResourceIndexSectionHeader indexHeader =
                BigEndianMarshal.ByteArrayToStructureLittleEndian<ResourceIndexSectionHeader>(buffer);
            pos += (uint)buffer.Length;

            ResourceIndexEntry[] indexes =
                new ResourceIndexEntry[(indexHeader.index_section_size -
                                        Marshal.SizeOf(typeof(ResourceIndexSectionHeader))) /
                                       Marshal.SizeOf(typeof(ResourceIndexEntry))];
            for(int i = 0; i < indexes.Length; i++)
            {
                buffer = new byte[Marshal.SizeOf(typeof(ResourceIndexEntry))];
                Array.Copy(data, pos, buffer, 0, buffer.Length);
                indexes[i] =  BigEndianMarshal.ByteArrayToStructureLittleEndian<ResourceIndexEntry>(buffer);
                pos        += (uint)buffer.Length;
            }

            pos = indexHeader.info_table_offset;
            string[]       types       = new string[header.resource_count];
            bool           terminated  = true;
            string?        currentType = null;
            string[]       names       = new string[header.resource_count];
            ResourceInfo[] infos       = new ResourceInfo[header.resource_count];

            for(int i = 0; i < header.resource_count; i++)
            {
                if(terminated)
                {
                    buffer = new byte[4];
                    Array.Copy(data, pos, buffer, 0, 4);
                    currentType =  Encoding.ASCII.GetString(buffer.Reverse().ToArray());
                    terminated  =  false;
                    pos         += 4;
                }

                buffer = new byte[Marshal.SizeOf(typeof(ResourceInfo))];
                Array.Copy(data, pos, buffer, 0, buffer.Length);
                infos[i] =  BigEndianMarshal.ByteArrayToStructureLittleEndian<ResourceInfo>(buffer);
                pos      += (uint)buffer.Length;
                buffer   =  new byte[infos[i].name_size - 1];
                Array.Copy(data, pos, buffer, 0, buffer.Length);
                names[i] =  Encoding.ASCII.GetString(buffer);
                pos      += (uint)(buffer.Length + 1);
                types[i] =  currentType!;

                if(BitConverter.ToInt32(data, (int)pos)     != -1 ||
                   BitConverter.ToInt32(data, (int)pos + 4) != -1) continue;

                terminated =  true;
                pos        += 8;
            }

            Dictionary<string, List<Resource>> rezzes = new Dictionary<string, List<Resource>>();
            for(int i = 0; i < header.resource_count; i++)
            {
                rezzes.TryGetValue(types[i], out List<Resource>? thisRezzes);

                if(thisRezzes == null) thisRezzes = new List<Resource>();

                Resource rez = new Resource
                {
                    Id    = infos[i].id,
                    Index = infos[i].index,
                    Name  = names[i],
                    Data  = new byte[indexes[infos[i].index - 1].size]
                };

                Array.Copy(data, indexes[infos[i].index - 1].offset, rez.Data, 0, rez.Data.Length);

                thisRezzes.Add(rez);
                rezzes.Remove(types[i]);
                rezzes.Add(types[i], thisRezzes);
            }

            List<ResourceTypeBlock> result = new List<ResourceTypeBlock>();
            foreach(KeyValuePair<string, List<Resource>> kvp in rezzes)
            {
                ResourceTypeBlock block = new ResourceTypeBlock {Type = kvp.Key, Resources = kvp.Value.ToArray()};
                result.Add(block);
            }

            return result.ToArray();
        }

        static ResourceTypeBlock[]? ResourceEdoced(byte[] data)
        {
            uint pos = 0;

            byte[] buffer = new byte[Marshal.SizeOf(typeof(ResourcesHeader))];
            if(buffer.Length > data.Length) return null;

            Array.Copy(data, pos, buffer, 0, buffer.Length);
            ResourcesHeader header = BigEndianMarshal.ByteArrayToStructureBigEndian<ResourcesHeader>(buffer);

            if(header.magic != Consts.RESOURCES_HEADER_MAGIC) return null;

            pos    = header.index_section_offset;
            buffer = new byte[Marshal.SizeOf(typeof(ResourceIndexSectionHeader))];
            if(pos + buffer.Length > data.Length) return null;

            Array.Copy(data, pos, buffer, 0, buffer.Length);
            ResourceIndexSectionHeader indexHeader =
                BigEndianMarshal.ByteArrayToStructureBigEndian<ResourceIndexSectionHeader>(buffer);
            pos += (uint)buffer.Length;

            ResourceIndexEntry[] indexes =
                new ResourceIndexEntry[(indexHeader.index_section_size -
                                        Marshal.SizeOf(typeof(ResourceIndexSectionHeader))) /
                                       Marshal.SizeOf(typeof(ResourceIndexEntry))];
            for(int i = 0; i < indexes.Length; i++)
            {
                buffer = new byte[Marshal.SizeOf(typeof(ResourceIndexEntry))];
                Array.Copy(data, pos, buffer, 0, buffer.Length);
                indexes[i] =  BigEndianMarshal.ByteArrayToStructureBigEndian<ResourceIndexEntry>(buffer);
                pos        += (uint)buffer.Length;
            }

            pos = indexHeader.info_table_offset;
            string[]       types       = new string[header.resource_count];
            bool           terminated  = true;
            string?        currentType = null;
            string[]       names       = new string[header.resource_count];
            ResourceInfo[] infos       = new ResourceInfo[header.resource_count];

            for(int i = 0; i < header.resource_count; i++)
            {
                if(terminated)
                {
                    buffer = new byte[4];
                    Array.Copy(data, pos, buffer, 0, 4);
                    currentType =  Encoding.ASCII.GetString(buffer.ToArray());
                    terminated  =  false;
                    pos         += 4;
                }

                buffer = new byte[Marshal.SizeOf(typeof(ResourceInfo))];
                Array.Copy(data, pos, buffer, 0, buffer.Length);
                infos[i] =  BigEndianMarshal.ByteArrayToStructureBigEndian<ResourceInfo>(buffer);
                pos      += (uint)buffer.Length;
                buffer   =  new byte[infos[i].name_size - 1];
                Array.Copy(data, pos, buffer, 0, buffer.Length);
                names[i] =  Encoding.ASCII.GetString(buffer);
                pos      += (uint)(buffer.Length + 1);
                types[i] =  currentType!;

                if(BitConverter.ToInt32(data, (int)pos)     != -1 ||
                   BitConverter.ToInt32(data, (int)pos + 4) != -1) continue;

                terminated =  true;
                pos        += 8;
            }

            Dictionary<string, List<Resource>> rezzes = new Dictionary<string, List<Resource>>();
            for(int i = 0; i < header.resource_count; i++)
            {
                rezzes.TryGetValue(types[i], out List<Resource>? thisRezzes);

                if(thisRezzes == null) thisRezzes = new List<Resource>();

                Resource rez = new Resource
                {
                    Id    = infos[i].id,
                    Index = infos[i].index,
                    Name  = names[i],
                    Data  = new byte[indexes[infos[i].index - 1].size]
                };

                Array.Copy(data, indexes[infos[i].index - 1].offset, rez.Data, 0, rez.Data.Length);

                thisRezzes.Add(rez);
                rezzes.Remove(types[i]);
                rezzes.Add(types[i], thisRezzes);
            }

            List<ResourceTypeBlock> result = new List<ResourceTypeBlock>();
            foreach(KeyValuePair<string, List<Resource>> kvp in rezzes)
            {
                ResourceTypeBlock block = new ResourceTypeBlock {Type = kvp.Key, Resources = kvp.Value.ToArray()};
                result.Add(block);
            }

            return result.ToArray();
        }
    }
}
