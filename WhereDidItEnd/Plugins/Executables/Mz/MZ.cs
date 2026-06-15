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

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Claunia.Encoding;
using WhereDidItEnd.Helpers;
using WhereDidItEnd.Plugins.Executables.Gem;
using WhereDidItEnd.Plugins.Executables.Shared;
using Architecture = WhereDidItEnd.Plugins.Executables.Shared.Architecture;
using OperatingSystem = WhereDidItEnd.Plugins.Executables.Shared.OperatingSystem;
using GemResources = WhereDidItEnd.Plugins.Executables.Gem.GEM;
using ClauniaEncoding = Claunia.Encoding.Encoding;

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

    private string _executablePath;
    private List<string> _strings = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="T:WhereDidItEnd.Plugins.Executables.Mz.MZ" /> class.
    /// </summary>
    /// <param name="path">Executable path.</param>
    public MZ(string path)
    {
        _executablePath = path;
        BaseStream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        ProbeResourceFile(path);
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

    public Stream? ResourceStream { get; private set; }

    public GemResources.ColorIcon[]? GemColorIcons { get; private set; }

    public GemResources.MagiCResourceHeader? ResourceHeader { get; private set; }

    public GemResources.GemResourceExtension? ResourceExtension { get; private set; }

    public GemResources.TreeObjectNode[]? ResourceObjectRoots { get; private set; }

    public byte[]? IconPng { get; private set; }

    public IEnumerable<string> Strings => _strings;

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

        if(ResourceStream != null)
        {
            try
            {
                ParseGemResources();
            }
            catch
            {
                // Resource parsing failed; keep base MZ properties
            }
        }
    }

    void ProbeResourceFile(string executablePath)
    {
        string directory    = Path.GetDirectoryName(executablePath) ?? "";
        string nameNoExt    = Path.GetFileNameWithoutExtension(executablePath);
        string[] extensions = {".rsc", ".RSC", ".rSc", ".rSC", ".Rsc", ".RsC", ".rsC", ".RSc"};

        foreach(string ext in extensions)
        {
            string resourcePath = Path.Combine(directory, nameNoExt + ext);
            if(File.Exists(resourcePath))
            {
                try
                {
                    ResourceStream = File.Open(resourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    return;
                }
                catch
                {
                    // Continue to next extension variant
                }
            }
        }
    }

    void ParseGemResources()
    {
        if(ResourceStream == null || ResourceStream.Length < Marshal.SizeOf(typeof(GemResources.GemResourceHeader)))
            return;

        ResourceStream.Position = 0;
        byte[] headerBuffer     = new byte[Marshal.SizeOf(typeof(GemResources.GemResourceHeader))];

        if(ResourceStream.Read(headerBuffer, 0, headerBuffer.Length) < headerBuffer.Length) return;

        GemResources.GemResourceHeader gemHeader = BigEndianMarshal.ByteArrayToStructureBigEndian<GemResources.GemResourceHeader>(headerBuffer);

        if(gemHeader.rsh_vrsn != 0 && gemHeader.rsh_vrsn != 1 && gemHeader.rsh_vrsn != 3 && gemHeader.rsh_vrsn != 4 &&
           gemHeader.rsh_vrsn != 5)
            return;

        if(gemHeader.rsh_vrsn == 3)
        {
            // MagiC format - re-read as MagiCResourceHeader
            ResourceStream.Position = 0;
            byte[] magiCHeaderBuffer = new byte[Marshal.SizeOf(typeof(GemResources.MagiCResourceHeader))];
            if(ResourceStream.Read(magiCHeaderBuffer, 0, magiCHeaderBuffer.Length) <
               magiCHeaderBuffer.Length)
                return;

            ResourceHeader = BigEndianMarshal.ByteArrayToStructureBigEndian<GemResources.MagiCResourceHeader>(
                magiCHeaderBuffer);
        }
        else
        {
            ResourceHeader = GemResources.GemToMagiC(gemHeader);
        }

        Type = gemHeader.rsh_vrsn == 3 ? "MagiC Executable" : "GEM Executable";

        RequiredOperatingSystem = new OperatingSystem
        {
            Name = gemHeader.rsh_vrsn == 3 ? "MagiC" : "PC-GEM"
        };

        if((ResourceHeader.Value.rsh_vrsn & 4) == 4)
        {
            if(ResourceStream.Length >= ResourceHeader.Value.rsh_rssize + Marshal.SizeOf(typeof(GemResources.GemResourceExtension)))
            {
                ResourceStream.Position = ResourceHeader.Value.rsh_rssize;
                byte[] extBuffer = new byte[Marshal.SizeOf(typeof(GemResources.GemResourceExtension))];
                if(ResourceStream.Read(extBuffer, 0, extBuffer.Length) == extBuffer.Length)
                {
                    ResourceExtension = BigEndianMarshal.ByteArrayToStructureBigEndian<GemResources.GemResourceExtension>(
                        extBuffer);
                    GemColorIcons = GemResources.GetColorIcons(ResourceStream, ResourceExtension.Value.color_ic, false,
                                                      ClauniaEncoding.GemEncoding);
                }
            }
        }

        if(ResourceHeader.Value.rsh_ntree > 0)
        {
            ResourceObjectRoots = ParseGemObjectTrees(ResourceHeader.Value);
        }
        else if(ResourceHeader.Value.rsh_nobs > 0)
        {
            GemResources.ObjectNode[] nodes = ReadGemObjectNodes((int)ResourceHeader.Value.rsh_object,
                                                        (int)ResourceHeader.Value.rsh_nobs);
            if(nodes != null && nodes.Length > 0)
            {
                var roots = new List<GemResources.TreeObjectNode>();
                var knownNodes = new List<short>();
                roots.Add(GemResources.ProcessResourceObject(nodes, ref knownNodes, 0, ResourceStream, _strings, false,
                                                    ClauniaEncoding.GemEncoding));
                ResourceObjectRoots = roots.ToArray();
            }
        }

        ExtractGemIcon();
    }

    GemResources.TreeObjectNode[]? ParseGemObjectTrees(GemResources.MagiCResourceHeader? header)
    {
        if(header == null) return null;

        if(ResourceStream.Length < header.Value.rsh_trindex + header.Value.rsh_ntree * 2) return null;

        ResourceStream.Position = (long)header.Value.rsh_trindex;
        ushort[] treeOffsets = new ushort[header.Value.rsh_ntree];
        byte[] offsetBuffer = new byte[2];

        for(int i = 0; i < header.Value.rsh_ntree; i++)
        {
            if(ResourceStream.Read(offsetBuffer, 0, 2) < 2) return null;
            // GEM resources are big-endian
            treeOffsets[i] = (ushort)((offsetBuffer[0] << 8) | offsetBuffer[1]);
        }

        var roots = new List<GemResources.TreeObjectNode>();

        foreach(ushort offset in treeOffsets)
        {
            GemResources.ObjectNode[] nodes = ReadGemObjectNodes((int)offset, (int)header.Value.rsh_nobs);
            if(nodes == null || nodes.Length == 0) continue;

            var knownNodes = new List<short>();
            roots.Add(GemResources.ProcessResourceObject(nodes, ref knownNodes, 0, ResourceStream, _strings, false,
                                               ClauniaEncoding.GemEncoding));
        }

        return roots.Count > 0 ? roots.ToArray() : null;
    }

    GemResources.ObjectNode[]? ReadGemObjectNodes(int offset, int count)
    {
        if(ResourceStream.Length < offset + count * Marshal.SizeOf(typeof(GemResources.ObjectNode))) return null;

        ResourceStream.Position = offset;
        GemResources.ObjectNode[] nodes = new GemResources.ObjectNode[count];

        byte[] nodeBuffer = new byte[Marshal.SizeOf(typeof(GemResources.ObjectNode))];

        for(int i = 0; i < count; i++)
        {
            if(ResourceStream.Read(nodeBuffer, 0, nodeBuffer.Length) < nodeBuffer.Length) return null;

            nodes[i] = BigEndianMarshal.ByteArrayToStructureBigEndian<GemResources.ObjectNode>(nodeBuffer);

            if((nodes[i].ob_flags & (ushort)GemResources.ObjectFlags.Lastob) != 0) break;
        }

        return nodes;
    }

    void ExtractGemIcon()
    {
        if(GemColorIcons is {Length: > 0})
        {
            GemResources.ColorIcon bestIcon = GemColorIcons[0];
            foreach(var icon in GemColorIcons)
            {
                if(icon?.Color is {Length: > 0} && icon.Color[0].Planes > (bestIcon?.Color?[0]?.Planes ?? 0))
                    bestIcon = icon;
            }

            if(bestIcon != null)
            {
                IconPng = IconRenderer.RenderColorIconToPng(bestIcon);
                if(IconPng != null) return;
            }
        }

        GemResources.TreeObjectNode firstIcon = FindFirstIcon(ResourceObjectRoots?[0]);
        if(firstIcon?.IconBlock != null)
        {
            IconPng = IconRenderer.RenderIconToPng(firstIcon.IconBlock, 1);
        }
    }

    GemResources.TreeObjectNode? FindFirstIcon(GemResources.TreeObjectNode? node)
    {
        if(node == null) return null;

        if(node.type == GemResources.ObjectTypes.G_ICON && node.IconBlock?.Data != null) return node;

        var childResult = FindFirstIcon(node.child);
        if(childResult != null) return childResult;

        return FindFirstIcon(node.sibling);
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