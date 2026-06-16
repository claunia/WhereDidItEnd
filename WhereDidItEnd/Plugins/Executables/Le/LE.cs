//
// LE.cs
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
using System.Text;
using WhereDidItEnd.Plugins.Executables.Mz;
using Architecture = WhereDidItEnd.Plugins.Executables.Shared.Architecture;
using OperatingSystem = WhereDidItEnd.Plugins.Executables.Shared.OperatingSystem;

namespace WhereDidItEnd.Plugins.Executables.Le;

public partial class LE
{
    MZ                    BaseExecutable;
    public LEHeader       Header;
    string                ModuleDescription;
    string                ModuleName;
    public ResidentName[] NonResidentNames;
    public ResidentName[] ResidentNames;

    public LE(string path)
    {
        BaseStream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        Initialize();
    }

    public LE(Stream stream)
    {
        BaseStream = stream;
        Initialize();
    }

    public LE(byte[] data)
    {
        BaseStream = new MemoryStream(data);
        Initialize();
    }

    public string DosExtender { get; private set; }

    public Stream BaseStream  { get; }
    public bool   IsBigEndian => false;
    public bool   Recognized  { get; private set; }
    public string Type        { get; private set; }

    public IEnumerable<Architecture> Architectures
    {
        get
        {
            return Header.cpu_type switch
                   {
                       (ushort)CpuType.I386 or (ushort)CpuType.I486 or (ushort)CpuType.I586 => new[]
                       {
                           Architecture.I386
                       },
                       (ushort)CpuType.I286 => new[]
                       {
                           Architecture.I286
                       },
                       _ => new[]
                       {
                           Architecture.I86
                       }
                   };
        }
    }

    public OperatingSystem     RequiredOperatingSystem { get; private set; }
    public IEnumerable<string> Strings                 { get; private set; }

    void Initialize()
    {
        Recognized = false;

        if(BaseStream == null) return;

        BaseExecutable = new MZ(BaseStream);

        if(!BaseExecutable.Recognized) return;

        if(BaseExecutable.Header.new_offset >= BaseStream.Length) return;

        BaseStream.Seek(BaseExecutable.Header.new_offset, SeekOrigin.Begin);
        var buffer = new byte[Marshal.SizeOf(typeof(LEHeader))];
        BaseStream.Read(buffer, 0, buffer.Length);
        IntPtr hdrPtr = Marshal.AllocHGlobal(buffer.Length);
        Marshal.Copy(buffer, 0, hdrPtr, buffer.Length);
        Header = (LEHeader)Marshal.PtrToStructure(hdrPtr, typeof(LEHeader));
        Marshal.FreeHGlobal(hdrPtr);

        if(Header.signature != SIGNATURE) return;

        Recognized = true;
        Type       = "Linear Executable (LE)";

        var reqOs = new OperatingSystem();

        switch((TargetOS)Header.os_type)
        {
            case TargetOS.OS2:
                reqOs.Name         = "OS/2";
                reqOs.MajorVersion = 1;
                reqOs.MinorVersion = 0;

                break;

            case TargetOS.Windows:
                reqOs.Name         = "Windows";
                reqOs.MajorVersion = 2;
                reqOs.MinorVersion = 0;

                break;

            case TargetOS.DOS4x:
                reqOs.Name         = "DOS";
                reqOs.MajorVersion = 4;
                reqOs.MinorVersion = 0;

                break;

            case TargetOS.Windows386:
                reqOs.Name         = "Windows 386";
                reqOs.MajorVersion = 3;
                reqOs.MinorVersion = 0;

                break;

            default:
                reqOs.Name = $"Unknown OS {Header.os_type}";

                break;
        }

        RequiredOperatingSystem = reqOs;

        ParseResidentNames();
        ParseNonResidentNames();
        DetectDosExtender();

        Strings = new List<string>();
    }

    void ParseResidentNames()
    {
        if(Header.resident_names_offset == 0) return;

        try
        {
            long namesOffset = BaseExecutable.Header.new_offset + Header.resident_names_offset;
            BaseStream.Seek(namesOffset, SeekOrigin.Begin);

            var names  = new List<ResidentName>();
            var buffer = new byte[256];

            while(BaseStream.Position < BaseStream.Length)
            {
                int lenByte = BaseStream.ReadByte();

                if(lenByte < 0 || lenByte == 0) break;

                int len = lenByte;
                BaseStream.Read(buffer, 0, len);
                string name = Encoding.ASCII.GetString(buffer, 0, len);

                var indexBytes = new byte[2];
                BaseStream.Read(indexBytes, 0, 2);
                var index = BitConverter.ToUInt16(indexBytes, 0);

                names.Add(new ResidentName
                {
                    name            = name,
                    entryTableIndex = index
                });

                if(names.Count == 1) ModuleName = name;
            }

            ResidentNames = names.ToArray();
        }
        catch {}
    }

    void ParseNonResidentNames()
    {
        if(Header.nonresident_names_offset == 0) return;

        try
        {
            BaseStream.Seek(Header.nonresident_names_offset, SeekOrigin.Begin);

            var names  = new List<ResidentName>();
            var buffer = new byte[256];

            while(BaseStream.Position < BaseStream.Length)
            {
                int lenByte = BaseStream.ReadByte();

                if(lenByte < 0 || lenByte == 0) break;

                int len = lenByte;
                BaseStream.Read(buffer, 0, len);
                string name = Encoding.ASCII.GetString(buffer, 0, len);

                var indexBytes = new byte[2];
                BaseStream.Read(indexBytes, 0, 2);
                var index = BitConverter.ToUInt16(indexBytes, 0);

                names.Add(new ResidentName
                {
                    name            = name,
                    entryTableIndex = index
                });

                if(names.Count == 1) ModuleDescription = name;
            }

            NonResidentNames = names.ToArray();
        }
        catch {}
    }

    void DetectDosExtender()
    {
        if(BaseStream == null) return;

        try
        {
            long dosOffset = BaseStream.Length > 0x240 + 512 ? 0x240 : 0;

            if(dosOffset > 0)
            {
                BaseStream.Seek(dosOffset, SeekOrigin.Begin);
                var buffer = new byte[512];
                int read   = BaseStream.Read(buffer, 0, Math.Min(buffer.Length, (int)(BaseStream.Length - dosOffset)));

                string dosStub = Encoding.ASCII.GetString(buffer, 0, read);

                if(dosStub.Contains("WATCOM C/C++", StringComparison.Ordinal))
                {
                    DosExtender = "DOS/4GW";

                    return;
                }

                if(dosStub.Contains("DOS/4G", StringComparison.Ordinal))
                {
                    DosExtender = "DOS/4G";

                    return;
                }
            }

            if(BaseStream.Length > 0x440 + 256)
            {
                BaseStream.Seek(0x440, SeekOrigin.Begin);
                var    buffer = new byte[256];
                int    read   = BaseStream.Read(buffer, 0, Math.Min(buffer.Length, (int)(BaseStream.Length - 0x440)));
                string stub   = Encoding.ASCII.GetString(buffer, 0, read);

                if(stub.Contains("CauseWay", StringComparison.Ordinal))
                {
                    DosExtender = "CauseWay";

                    return;
                }
            }

            if(BaseStream.Length > 0x40 + 128)
            {
                BaseStream.Seek(0x40, SeekOrigin.Begin);
                var    buffer = new byte[128];
                int    read   = BaseStream.Read(buffer, 0, Math.Min(buffer.Length, (int)(BaseStream.Length - 0x40)));
                string stub   = Encoding.ASCII.GetString(buffer, 0, read);

                if(stub.Contains("PMODE/W", StringComparison.Ordinal))
                {
                    DosExtender = "PMODE/W";

                    return;
                }

                if(stub.Contains("DOS/32A", StringComparison.Ordinal))
                {
                    DosExtender = "DOS/32A";

                    return;
                }

                if(stub.Contains("STUB/32", StringComparison.Ordinal)) DosExtender = "DOS/32A";
            }
        }
        catch {}
    }
}