//
// AtariSt.cs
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
using WhereDidItEnd.Plugins.Executables.Gem;
using Architecture = WhereDidItEnd.Plugins.Executables.Shared.Architecture;
using OperatingSystem = WhereDidItEnd.Plugins.Executables.Shared.OperatingSystem;
using GemResources = WhereDidItEnd.Plugins.Executables.Gem.GEM;
using ClauniaEncoding = Claunia.Encoding.Encoding;

namespace WhereDidItEnd.Plugins.Executables.AtariSt;

public partial class AtariSt
{
    GemResources.GemResourceExtension? _resourceExtension;
    GemResources.MagiCResourceHeader?  _resourceHeader;
    SymbolEntry[]                      _symbols;

    public AtariSt(string path)
    {
        BaseStream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        string pathDir          = Path.GetDirectoryName(path);
        string filename         = Path.GetFileNameWithoutExtension(path);
        string testPath         = Path.Combine(pathDir, filename);
        string resourceFilePath = null;

        if(File.Exists(testPath + ".rsc"))
            resourceFilePath = testPath + ".rsc";
        else if(File.Exists(testPath + ".rsC"))
            resourceFilePath = testPath + ".rsC";
        else if(File.Exists(testPath + ".rSc"))
            resourceFilePath = testPath + ".rSc";
        else if(File.Exists(testPath + ".rSC"))
            resourceFilePath = testPath + ".rSC";
        else if(File.Exists(testPath + ".Rsc"))
            resourceFilePath = testPath + ".Rsc";
        else if(File.Exists(testPath + ".RsC"))
            resourceFilePath = testPath + ".RsC";
        else if(File.Exists(testPath + ".RSc"))
            resourceFilePath                                     = testPath + ".RSc";
        else if(File.Exists(testPath + ".RSC")) resourceFilePath = testPath + ".RSC";

        if(resourceFilePath != null)
            ResourceStream = File.Open(resourceFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        Initialize();
    }

    public AtariSt(Stream stream)
    {
        BaseStream = stream;
        Initialize();
    }

    public AtariSt(byte[] data)
    {
        BaseStream = new MemoryStream(data);
        Initialize();
    }

    public AtariHeader Header      { get; private set; }
    public Stream      BaseStream  { get; }
    public bool        IsBigEndian => true;
    public bool        Recognized  { get; private set; }
    public string      Type        { get; private set; }
    public byte[]?     IconPng     { get; private set; }

    public IEnumerable<Architecture> Architectures
    {
        get
        {
            return new[]
            {
                Architecture.M68K
            };
        }
    }

    public OperatingSystem     RequiredOperatingSystem { get; private set; }
    public IEnumerable<string> Strings                 { get; private set; }
    public Stream              ResourceStream          { get; }

    public GemResources.ColorIcon[]? GemColorIcons { get; private set; }

    public GemResources.MagiCResourceHeader?  ResourceHeader      => _resourceHeader;
    public GemResources.GemResourceExtension? ResourceExtension   => _resourceExtension;
    public GemResources.TreeObjectNode[]?     ResourceObjectRoots { get; private set; }

    void Initialize()
    {
        Recognized = false;

        if(BaseStream == null) return;

        var buffer = new byte[Marshal.SizeOf(typeof(AtariHeader))];
        BaseStream.Position = 0;
        BaseStream.Read(buffer, 0, buffer.Length);
        Header     = BigEndianMarshal.ByteArrayToStructureBigEndian<AtariHeader>(buffer);
        Recognized = Header.signature == SIGNATURE;

        if(!Recognized) return;

        Type = "Atari ST executable";

        var strings = new List<string>();

        if(Header.symb_len != 0)
        {
            BaseStream.Position = 0x1C + Header.text_len + Header.data_len;
            buffer              = new byte[Marshal.SizeOf(typeof(SymbolEntry))];
            _symbols            = new SymbolEntry[Header.symb_len / Marshal.SizeOf(typeof(SymbolEntry))];

            for(var i = 0; i < _symbols.Length; i++)
            {
                BaseStream.Read(buffer, 0, buffer.Length);
                _symbols[i]      = new SymbolEntry();
                _symbols[i]      = BigEndianMarshal.ByteArrayToStructureBigEndian<SymbolEntry>(buffer);
                _symbols[i].type = (SymbolType)Swapping.Swap((ushort)_symbols[i].type);
                strings.Add(StringHandlers.CToString(_symbols[i].name, ClauniaEncoding.AtariStEncoding));
            }
        }

        var reqOs = new OperatingSystem
        {
            Name = Header.mint == MINT_SIGNATURE ? "MiNT" : "Atari TOS"
        };

        RequiredOperatingSystem = reqOs;

        if(ResourceStream == null)
        {
            Strings = strings.Count > 0 ? strings.Distinct() : Array.Empty<string>();

            return;
        }

        try
        {
            buffer                  = new byte[Marshal.SizeOf(typeof(GemResources.GemResourceHeader))];
            ResourceStream.Position = 0;
            ResourceStream.Read(buffer, 0, buffer.Length);

            GemResources.GemResourceHeader gemResourceHeader =
                BigEndianMarshal.ByteArrayToStructureBigEndian<GemResources.GemResourceHeader>(buffer);

            if(gemResourceHeader.rsh_vrsn != 0 &&
               gemResourceHeader.rsh_vrsn != 1 &&
               gemResourceHeader.rsh_vrsn != 3 &&
               gemResourceHeader.rsh_vrsn != 4 &&
               gemResourceHeader.rsh_vrsn != 5)
                return;

            if(gemResourceHeader.rsh_vrsn == 3)
            {
                buffer                  = new byte[Marshal.SizeOf(typeof(GemResources.MagiCResourceHeader))];
                ResourceStream.Position = 0;
                ResourceStream.Read(buffer, 0, buffer.Length);

                _resourceHeader =
                    BigEndianMarshal.ByteArrayToStructureBigEndian<GemResources.MagiCResourceHeader>(buffer);

                RequiredOperatingSystem = new OperatingSystem
                {
                    Name = "MagiC"
                };
            }
            else
                _resourceHeader = GemResources.GemToMagiC(gemResourceHeader);

            if((_resourceHeader?.rsh_vrsn & 4) == 4)
            {
                buffer                  = new byte[Marshal.SizeOf(typeof(GemResources.GemResourceExtension))];
                ResourceStream.Position = _resourceHeader.Value.rsh_rssize;
                ResourceStream.Read(buffer, 0, buffer.Length);

                _resourceExtension =
                    BigEndianMarshal.ByteArrayToStructureBigEndian<GemResources.GemResourceExtension>(buffer);

                GemColorIcons = GemResources.GetColorIcons(ResourceStream,
                                                           _resourceExtension.Value.color_ic,
                                                           true,
                                                           ClauniaEncoding.AtariStEncoding);
            }

            if(_resourceHeader?.rsh_ntree > 0)
            {
                ResourceStream.Position = _resourceHeader.Value.rsh_trindex;
                var treeOffsets = new int[_resourceHeader.Value.rsh_ntree];
                var tmp         = new byte[4];

                for(var i = 0; i < _resourceHeader.Value.rsh_ntree; i++)
                {
                    ResourceStream.Read(tmp, 0, 4);
                    treeOffsets[i] = BitConverter.ToInt32(tmp.Reverse().ToArray(), 0);
                }

                ResourceObjectRoots = new GemResources.TreeObjectNode[_resourceHeader.Value.rsh_ntree];

                for(var i = 0; i < _resourceHeader.Value.rsh_ntree; i++)
                {
                    if(treeOffsets[i] <= 0 || treeOffsets[i] >= ResourceStream.Length) continue;

                    ResourceStream.Position = treeOffsets[i];

                    var nodes = new List<GemResources.ObjectNode>();

                    while(true)
                    {
                        buffer = new byte[Marshal.SizeOf(typeof(GemResources.ObjectNode))];
                        ResourceStream.Read(buffer, 0, buffer.Length);

                        GemResources.ObjectNode node =
                            BigEndianMarshal.ByteArrayToStructureBigEndian<GemResources.ObjectNode>(buffer);

                        nodes.Add(node);

                        if(((GemResources.ObjectFlags)node.ob_flags).HasFlag(GemResources.ObjectFlags.Lastob)) break;
                    }

                    var knownNodes = new List<short>();

                    ResourceObjectRoots[i] =
                        GemResources.ProcessResourceObject(nodes,
                                                           ref knownNodes,
                                                           0,
                                                           ResourceStream,
                                                           strings,
                                                           true,
                                                           ClauniaEncoding.AtariStEncoding);
                }
            }
            else if(_resourceHeader?.rsh_nobs > 0)
            {
                var nodes = new GemResources.ObjectNode[_resourceHeader.Value.rsh_nobs];

                ResourceStream.Position = _resourceHeader.Value.rsh_object;

                for(short i = 0; i < _resourceHeader.Value.rsh_nobs; i++)
                {
                    buffer = new byte[Marshal.SizeOf(typeof(GemResources.ObjectNode))];
                    ResourceStream.Read(buffer, 0, buffer.Length);
                    nodes[i] = BigEndianMarshal.ByteArrayToStructureBigEndian<GemResources.ObjectNode>(buffer);
                }

                var knownNodes = new List<short>();
                ResourceObjectRoots = new GemResources.TreeObjectNode[1];

                ResourceObjectRoots[0] =
                    GemResources.ProcessResourceObject(nodes,
                                                       ref knownNodes,
                                                       0,
                                                       ResourceStream,
                                                       strings,
                                                       true,
                                                       ClauniaEncoding.AtariStEncoding);
            }

            ExtractIcon();
        }
        catch
        {
            // Silently ignore GEM resource parsing errors
        }

        if(strings.Count > 0)
        {
            strings.Sort();
            Strings = strings.Distinct();
        }
        else
            Strings = Array.Empty<string>();
    }

    void ExtractIcon()
    {
        if(GemColorIcons is { Length: > 0 })
        {
            IconPng = IconRenderer.RenderColorIconToPng(GemColorIcons[0]);

            if(IconPng != null) return;
        }

        GEM.TreeObjectNode firstIconNode             = FindFirstIcon(ResourceObjectRoots?[0]);
        if(firstIconNode?.IconBlock != null) IconPng = IconRenderer.RenderIconToPng(firstIconNode.IconBlock);
    }

    GemResources.TreeObjectNode? FindFirstIcon(GemResources.TreeObjectNode? node)
    {
        if(node == null) return null;

        if(node.IconBlock != null) return node;

        GEM.TreeObjectNode? found = FindFirstIcon(node.child);

        if(found != null) return found;

        return FindFirstIcon(node.sibling);
    }
}