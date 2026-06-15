//
// MZ.cs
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
using Architecture = WhereDidItEnd.Plugins.Executables.Shared.Architecture;
using OperatingSystem = WhereDidItEnd.Plugins.Executables.Shared.OperatingSystem;

namespace WhereDidItEnd.Plugins.Executables.Mz;

/// <summary>
///     Represents a DOS relocatable executable
/// </summary>
public partial class MZ
{
    /// <summary>
    ///     Header for this executable
    /// </summary>
    internal MZHeader Header;

    /// <summary>
    ///     Initializes a new instance of the <see cref="T:WhereDidItEnd.Plugins.Executables.Mz.MZ" /> class.
    /// </summary>
    /// <param name="path">Executable path.</param>
    public MZ(string path)
    {
        BaseStream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        Initialize();
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="T:WhereDidItEnd.Plugins.Executables.Mz.MZ" /> class.
    /// </summary>
    /// <param name="stream">Stream containing the executable.</param>
    public MZ(Stream stream)
    {
        BaseStream = stream;
        Initialize();
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="T:WhereDidItEnd.Plugins.Executables.Mz.MZ" /> class.
    /// </summary>
    /// <param name="data">Byte array containing the executable.</param>
    public MZ(byte[] data)
    {
        BaseStream = new MemoryStream(data);
        Initialize();
    }

    /// <summary>
    ///     The <see cref="FileStream" /> that contains the executable represented by this instance
    /// </summary>
    public Stream BaseStream { get; }

    public bool IsBigEndian => false;

    /// <summary>
    ///     If true this instance correctly represents a DOS relocatable executable
    /// </summary>
    public bool Recognized { get; private set; }

    public string Type { get; private set; }

    public IEnumerable<Architecture> Architectures => new[]
    {
        Architecture.I86
    };

    public OperatingSystem RequiredOperatingSystem { get; private set; }

    public IEnumerable<string> Strings => Enumerable.Empty<string>();

    public IEnumerable<Segment> Segments => Enumerable.Empty<Segment>();

    public string? DosExtender { get; private set; }

    void Initialize()
    {
        Recognized = false;

        if(BaseStream == null) return;

        var buffer = new byte[Marshal.SizeOf(typeof(MZHeader))];

        BaseStream.Position = 0;

        if(BaseStream.Read(buffer, 0, buffer.Length) < buffer.Length) return;

        Header     = BigEndianMarshal.ByteArrayToStructureLittleEndian<MZHeader>(buffer);
        Recognized = Header.signature == SIGNATURE;

        if(!Recognized) return;

        Type = "DOS Executable (MZ)";

        RequiredOperatingSystem = new OperatingSystem
        {
            Name = "DOS"
        };

        DosExtender = DosExtenders.Detect(BaseStream, Header);
    }

    /// <summary>
    ///     Identifies if the specified executable is a DOS relocatable executable
    /// </summary>
    /// <returns><c>true</c> if the specified executable is a DOS relocatable executable, <c>false</c> otherwise.</returns>
    /// <param name="path">Executable path.</param>
    public static bool Identify(string path)
    {
        using FileStream exeFs = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        return Identify(exeFs);
    }

    /// <summary>
    ///     Identifies if the specified executable is a DOS relocatable executable
    /// </summary>
    /// <returns><c>true</c> if the specified executable is a DOS relocatable executable, <c>false</c> otherwise.</returns>
    /// <param name="stream">Stream containing the executable.</param>
    public static bool Identify(Stream stream)
    {
        var buffer = new byte[Marshal.SizeOf(typeof(MZHeader))];

        stream.Position = 0;

        if(stream.Read(buffer, 0, buffer.Length) < buffer.Length) return false;

        MZHeader mzHdr = BigEndianMarshal.ByteArrayToStructureLittleEndian<MZHeader>(buffer);

        return mzHdr.signature == SIGNATURE;
    }
}