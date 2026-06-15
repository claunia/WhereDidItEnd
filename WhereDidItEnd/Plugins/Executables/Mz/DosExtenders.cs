//
// DosExtenders.cs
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

namespace WhereDidItEnd.Plugins.Executables.Mz;

internal static class DosExtenders
{
    internal static string? Detect(Stream stream, MZ.MZHeader header)
    {
        if(stream == null || !stream.CanSeek || !stream.CanRead) return null;

        long stubOffset = (long)header.header_paragraphs * 16;

        if(stubOffset < 0 || stubOffset >= stream.Length) return null;

        // Try stub-relative checks first
        string? result = DetectStubRelative(stream, stubOffset);

        if(result != null) return result;

        // Try fixed-offset checks
        return DetectFixedOffset(stream);
    }

    private static string? DetectStubRelative(Stream stream, long stubOffset)
    {
        const int readSize = 0x5000;
        var       buffer   = new byte[Math.Min(readSize, stream.Length - stubOffset)];

        stream.Position = stubOffset;
        int bytesRead = stream.Read(buffer, 0, buffer.Length);

        if(bytesRead == 0) return null;

        // Check for "32STUB" (Borland-related)
        if(StartsWith(buffer, "32STUB"))
        {
            if(Contains(buffer, "32rtm-stub for PE files")) return "Borland 32rtm DOS extender (stub)";
            if(Contains(buffer, "Phar Lap Software, Inc.")) return "Phar Lap TNT DOS extender";
            if(Contains(buffer, "Can't find DOSWIN32.RTM")) return "DosWin32 DOS extender (stub)";
            if(Contains(buffer, "Stub failed to find DOS/4G extender.")) return "DOS/4G DOS extender (stub)";
        }

        // HX DOS extender: check for embedded DPMI host signature
        if(buffer.Length >= 8)
        {
            // Read as little-endian ulong and mask: 0xffff0000ff
            var value = BitConverter.ToUInt64(buffer, 0);

            if((value & 0xffff0000ffUL) == 0x494d0000e9UL) return "HX DOS extender (embedded with DPMI host)";
        }

        if(Contains(buffer, "cannot find loader DPMILD32.EXE")) return "HX DOS extender (stub)";
        if(Contains(buffer, "PATH=HDPMI32.EXE")) return "HX DOS extender (embedded without DPMI host)";
        if(Contains(buffer, "DPMILD32:")) return "HX DOS extender (embedded without DPMI host)";

        // DJGPP go32
        if(StartsWith(buffer, "go32stub")) return "DJGPP go32 DOS extender";

        // emx
        if(StartsWith(buffer, "emx")) return "emx";

        // WDOS/X
        if(StartsWith(buffer, "$WdX")) return "WDOS/X DOS extender";

        // DOS/4G or DOS/16M in the stub (check DOS/4G first for priority)
        if(Contains(buffer, "DOS/4G")) return "DOS/4G DOS extender (embedded)";
        if(Contains(buffer, "DOS/16M")) return "DOS/16M DOS extender (embedded)";

        return null;
    }

    private static string? DetectFixedOffset(Stream stream)
    {
        // Check fixed offsets: 0x40, 0x240, 0x440, etc.
        byte[] buf40 = ReadAtOffset(stream, 0x40, 0x100);

        if(buf40 != null)
        {
            if(Contains(buf40, "PMODE/W")) return "PMODE/W DOS extender";
            if(Contains(buf40, "STUB/32A")) return "DOS/32A DOS extender (stub)";
            if(Contains(buf40, "STUB/32C")) return "DOS/32A DOS extender (configurable stub)";
            if(Contains(buf40, "DOS/32A")) return "DOS/32A DOS extender (embedded)";
        }

        byte[] buf240 = ReadAtOffset(stream, 0x240, 0x200);

        if(buf240 != null)
        {
            if(Contains(buf240, "WATCOM C/C++")) return "DOS/4GW DOS extender";
            if(Contains(buf240, "DOS/4G")) return "DOS/4G DOS extender";
        }

        byte[] buf440 = ReadAtOffset(stream, 0x440, 0x100);

        if(buf440 != null)
        {
            if(Contains(buf440, "CauseWay DOS Extender")) return "CauseWay DOS extender";
        }

        return null;
    }

    private static byte[]? ReadAtOffset(Stream stream, long offset, int size)
    {
        if(offset < 0 || offset >= stream.Length) return null;

        var toRead = (int)Math.Min(size, stream.Length - offset);

        if(toRead <= 0) return null;

        var buffer = new byte[toRead];
        stream.Position = offset;
        int bytesRead = stream.Read(buffer, 0, toRead);

        return bytesRead > 0 ? buffer : null;
    }

    private static bool StartsWith(byte[] buffer, string text)
    {
        if(buffer == null || text == null || buffer.Length < text.Length) return false;

        for(var i = 0; i < text.Length; i++)
        {
            if(buffer[i] != (byte)text[i]) return false;
        }

        return true;
    }

    private static bool Contains(byte[] buffer, string text)
    {
        if(buffer == null || text == null || text.Length == 0 || buffer.Length < text.Length) return false;

        for(var i = 0; i <= buffer.Length - text.Length; i++)
        {
            var match = true;

            for(var j = 0; j < text.Length; j++)
            {
                if(buffer[i + j] != (byte)text[j])
                {
                    match = false;

                    break;
                }
            }

            if(match) return true;
        }

        return false;
    }
}