//
// COFF.cs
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
using WhereDidItEnd.Helpers;
using WhereDidItEnd.Plugins.Executables.Shared;

namespace WhereDidItEnd.Plugins.Executables.Coff;

public partial class COFF
{
    public COFF(string path)
    {
        BaseStream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        Initialize();
    }

    public COFF(Stream stream)
    {
        BaseStream = stream;
        Initialize();
    }

    public COFF(byte[] data)
    {
        BaseStream = new MemoryStream(data);
        Initialize();
    }

    public COFFHeader Header { get; private set; }
    public Stream BaseStream { get; }
    public bool IsBigEndian { get; private set; }
    public bool Recognized { get; private set; }
    public string Type { get; private set; } = "";
    public IEnumerable<Shared.Architecture> Architectures => new[] { MachineTypeToArchitecture(Header.machine) };
    public string Information => GetInfo(Header);
    public bool IsDjgpp { get; private set; }

    void Initialize()
    {
        Recognized = false;
        IsDjgpp = false;
        if(BaseStream == null) return;

        // Check if it might be a DJGPP/MZ+COFF hybrid
        byte[] headerBuffer = new byte[Math.Max(0x100, Marshal.SizeOf(typeof(COFFHeader)))];
        BaseStream.Position = 0;
        int headerRead = BaseStream.Read(headerBuffer, 0, Math.Min(headerBuffer.Length, 0x100));

        if(headerRead >= 0x10 && headerBuffer[0] == 0x4D && headerBuffer[1] == 0x5A)
        {
            // It's an MZ header. Check if it's DJGPP by looking for "go32stub" at the DOS extender offset
            if(headerRead >= 0x0A)
            {
                ushort headerParagraphs = BitConverter.ToUInt16(headerBuffer, 0x08);
                long stubOffset = (long)headerParagraphs * 16;

                // Check if stub offset is reasonable and has go32stub signature
                if(stubOffset > 0 && stubOffset < BaseStream.Length)
                {
                    byte[] stubBuffer = new byte[Math.Min(8, BaseStream.Length - stubOffset)];
                    BaseStream.Position = stubOffset;
                    int stubRead = BaseStream.Read(stubBuffer, 0, stubBuffer.Length);

                    if(stubRead == 8 && IsGo32Stub(stubBuffer))
                    {
                        // It's DJGPP - COFF header is at fixed offset 0x800
                        byte[] coffBuffer = new byte[Marshal.SizeOf(typeof(COFFHeader))];
                        BaseStream.Position = 0x800;
                        int coffRead = BaseStream.Read(coffBuffer, 0, coffBuffer.Length);
                        if(coffRead == coffBuffer.Length && TryParseCOFFHeader(coffBuffer))
                        {
                            IsDjgpp = true;
                            return;
                        }
                    }
                }
            }
        }

        // Try standard COFF at position 0
        byte[] buffer = new byte[Marshal.SizeOf(typeof(COFFHeader))];
        BaseStream.Position = 0;
        int read = BaseStream.Read(buffer, 0, buffer.Length);
        if(read >= buffer.Length)
        {
            TryParseCOFFHeader(buffer);
        }
    }

    static bool IsGo32Stub(byte[] buffer)
    {
        if(buffer.Length < 8) return false;
        return buffer[0] == (byte)'g' && buffer[1] == (byte)'o' && buffer[2] == (byte)'3' &&
               buffer[3] == (byte)'2' && buffer[4] == (byte)'s' && buffer[5] == (byte)'t' &&
               buffer[6] == (byte)'u' && buffer[7] == (byte)'b';
    }

    bool TryParseCOFFHeader(byte[] buffer)
    {
        Header = BigEndianMarshal.ByteArrayToStructureLittleEndian<COFFHeader>(buffer);

        Recognized = IsStandardMagic(Header.optionalHeader.magic) || Header.optionalHeader.magic == APOLLO_MAGIC ||
                     IsValidCOFFHeader(Header, false);
        IsBigEndian = false;

        if(!Recognized)
        {
            Header = SwapHeader(Header);
            Recognized = IsStandardMagic(Header.optionalHeader.magic) || Header.optionalHeader.magic == APOLLO_MAGIC ||
                         IsValidCOFFHeader(Header, true);
            IsBigEndian = Recognized;
        }

        if(!Recognized) return false;

        Type = "Common Object File Format (COFF)";
        return true;
    }

    static bool IsStandardMagic(ushort magic)
    {
        return magic == STMAGIC || magic == OMAGIC ||
               magic == JMAGIC  || magic == DMAGIC ||
               magic == ZMAGIC  || magic == SHMAGIC;
    }

    static bool IsValidCOFFHeader(COFFHeader header, bool isBigEndian)
    {
        // For files without optional headers (sizeOfOptionalHeader == 0), validate by machine type and structure
        if(header.sizeOfOptionalHeader == 0)
        {
            // Check if machine type is valid (non-zero, not obviously garbage)
            return header.machine != 0 && header.numberOfSections > 0 && header.numberOfSections < 0x1000;
        }

        // If we have an optional header but magic is 0, still might be valid ECOFF
        if(header.optionalHeader.magic == 0 && header.sizeOfOptionalHeader > 0)
        {
            // Could be ECOFF or other variant with unusual magic
            return header.machine != 0 && header.numberOfSections > 0 && header.numberOfSections < 0x1000;
        }

        return false;
    }

    static COFFHeader SwapHeader(COFFHeader header)
    {
        COFFHeader swapped = BigEndianMarshal.SwapStructureMembersEndian(header);
        swapped.characteristics = (Characteristics)Swapping.Swap((ushort)header.characteristics);
        swapped.machine = (MachineTypes)Swapping.Swap((ushort)header.machine);
        swapped.optionalHeader = BigEndianMarshal.SwapStructureMembersEndian(header.optionalHeader);
        return swapped;
    }
}
