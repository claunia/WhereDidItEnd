//
// Geos.cs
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

namespace WhereDidItEnd.Plugins.Executables.Geos;

public partial class Geos
{
    GeodeHeader? header;
    GeodeHeaderV2? header2;
    ApplicationHeader? appHeader;
    ApplicationHeaderV2? appHeader2;
    Export[] exports = Array.Empty<Export>();
    Import[] imports = Array.Empty<Import>();
    SegmentDescriptor[] segments = Array.Empty<SegmentDescriptor>();
    bool isNewHeader;
    Encoding geosEncoding = Claunia.Encoding.Encoding.GeosEncoding;

    public Stream BaseStream { get; }
    public bool Recognized { get; private set; }
    public string Type => isNewHeader ? "GEOS executable v2" : "GEOS executable v1";
    public IEnumerable<string> Strings { get; private set; } = Enumerable.Empty<string>();
    public string? Information { get; private set; }
    public byte[]? Icon { get; private set; }
    public byte[]? Thumbnail { get; private set; }

    public Geos(string path)
    {
        BaseStream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        Initialize();
    }

    public Geos(Stream stream)
    {
        BaseStream = stream;
        Initialize();
    }

    public Geos(byte[] data)
    {
        BaseStream = new MemoryStream(data);
        Initialize();
    }

    void Initialize()
    {
        Recognized = false;
        if(BaseStream == null || BaseStream.Length < Marshal.SizeOf(typeof(GeodeHeaderV2)))
            return;

        BaseStream.Seek(0, SeekOrigin.Begin);
        var buffer = new byte[Marshal.SizeOf(typeof(GeodeHeaderV2))];
        if(BaseStream.Read(buffer, 0, buffer.Length) < buffer.Length)
            return;

        header = ByteArrayToStructure<GeodeHeader>(buffer);
        header2 = ByteArrayToStructure<GeodeHeaderV2>(buffer);

        Recognized = (header.Value.magic == GEOS_ID && header.Value.type == FileType.GFT_EXECUTABLE) ||
                     (header2.Value.magic == GEOS2_ID && header2.Value.type == FileType2.GFT_EXECUTABLE);

        if(!Recognized)
            return;

        isNewHeader = header2.Value.magic == GEOS2_ID;
        uint segmentBase = 0;

        var strings = new List<string>();

        if(isNewHeader)
        {
            strings.Add(DecodeCString(header2.Value.name));
            strings.Add(DecodeCString(header2.Value.copyright));
            strings.Add(DecodeCString(header2.Value.info));

            BaseStream.Position = Marshal.SizeOf(typeof(GeodeHeaderV2));
            buffer = new byte[Marshal.SizeOf(typeof(ApplicationHeaderV2))];
            segmentBase = (uint)Marshal.SizeOf(typeof(GeodeHeaderV2));

            if(BaseStream.Read(buffer, 0, buffer.Length) < buffer.Length)
                return;

            appHeader2 = ByteArrayToStructure<ApplicationHeaderV2>(buffer);
            imports = new Import[appHeader2.Value.imports];
            exports = new Export[appHeader2.Value.exports];
            segments = new SegmentDescriptor[appHeader2.Value.segments];

            strings.Add($"{DecodeCString(appHeader2.Value.name).Trim()}.{DecodeCString(appHeader2.Value.extension).Trim()}");
        }
        else
        {
            strings.Add(DecodeCString(header.Value.name));
            strings.Add(DecodeCString(header.Value.copyright));
            strings.Add(DecodeCString(header.Value.info));

            BaseStream.Position = Marshal.SizeOf(typeof(GeodeHeader));
            buffer = new byte[Marshal.SizeOf(typeof(ApplicationHeader))];

            if(BaseStream.Read(buffer, 0, buffer.Length) < buffer.Length)
                return;

            appHeader = ByteArrayToStructure<ApplicationHeader>(buffer);
            imports = new Import[appHeader.Value.imports];
            exports = new Export[appHeader.Value.exports];
            segments = new SegmentDescriptor[appHeader.Value.segments];

            strings.Add($"{DecodeCString(appHeader.Value.name).Trim()}.{DecodeCString(appHeader.Value.extension).Trim()}");
        }

        buffer = new byte[Marshal.SizeOf(typeof(Import))];
        for(int i = 0; i < imports.Length; i++)
        {
            if(BaseStream.Read(buffer, 0, buffer.Length) < buffer.Length)
                break;
            imports[i] = ByteArrayToStructure<Import>(buffer);
            strings.Add(DecodeCString(imports[i].name).Trim());
        }

        buffer = new byte[Marshal.SizeOf(typeof(Export))];
        for(int i = 0; i < exports.Length; i++)
        {
            if(BaseStream.Read(buffer, 0, buffer.Length) < buffer.Length)
                break;
            exports[i] = ByteArrayToStructure<Export>(buffer);
        }

        if(segments.Length > 0)
        {
            buffer = new byte[Marshal.SizeOf(typeof(SegmentDescriptor)) * segments.Length];
            if(BaseStream.Read(buffer, 0, buffer.Length) >= buffer.Length)
            {
                for(int i = 0; i < segments.Length; i++)
                {
                    segments[i].length = BitConverter.ToUInt16(buffer, 2 * i);
                    segments[i].offset = BitConverter.ToUInt32(buffer, 2 * segments.Length + 4 * i) + segmentBase;
                    segments[i].relocs_length = BitConverter.ToUInt16(buffer, 6 * segments.Length + 2 * i);
                    segments[i].flags = (SegmentFlags)BitConverter.ToUInt16(buffer, 8 * segments.Length + 2 * i);
                }
            }
        }

        strings.RemoveAll(s => string.IsNullOrEmpty(s));
        Strings = strings;

        ExtractIcon();
        GenerateInformation();
    }

    void ExtractIcon()
    {
        try
        {
            uint tokenres_segment = isNewHeader ? appHeader2.Value.tokenres_segment : appHeader.Value.tokenres_segment;
            uint tokenres_item = isNewHeader ? appHeader2.Value.tokenres_item : appHeader.Value.tokenres_item;

            if(tokenres_segment >= segments.Length)
                return;

            var segDesc = segments[tokenres_segment];
            if((segDesc.flags & SegmentFlags.HAF_OBJECT_RESOURCE) == 0)
                return;

            BaseStream.Seek((long)segDesc.offset, SeekOrigin.Begin);
            var lmemHeader = new byte[Marshal.SizeOf(typeof(LMemBlockHeader))];
            if(BaseStream.Read(lmemHeader, 0, lmemHeader.Length) < lmemHeader.Length)
                return;

            var header = ByteArrayToStructure<LMemBlockHeader>(lmemHeader);
            ushort[] handleTable = new ushort[header.nHandles];
            var handleData = new byte[header.nHandles * 2];
            if(BaseStream.Read(handleData, 0, handleData.Length) < handleData.Length)
                return;

            for(int i = 0; i < header.nHandles; i++)
                handleTable[i] = BitConverter.ToUInt16(handleData, i * 2);

            if(tokenres_item >= handleTable.Length || handleTable[tokenres_item] == 0)
                return;

            BaseStream.Seek((long)segDesc.offset + handleTable[tokenres_item], SeekOrigin.Begin);
            var chunkData = new byte[Math.Min(4096, (int)segDesc.length)];
            int bytesRead = BaseStream.Read(chunkData, 0, chunkData.Length);
            if(bytesRead < 1)
                return;

            byte vmType = chunkData[0];
            if((vmType & VMT_MONIKER_LIST) != 0)
            {
                Icon = ExtractFromMonikerList(chunkData, bytesRead, segDesc.offset);
            }
            else if((vmType & VMT_GSTRING) != 0)
            {
                Icon = ExtractFromGString(chunkData, bytesRead, segDesc.offset);
            }

            if(Icon != null && Icon.Length > 0)
            {
                Thumbnail = ResizeIcon(Icon, 1024);
                Icon = ResizeIcon(Icon, 256);
            }
        }
        catch
        {
            // Icon extraction is optional
        }
    }

    byte[]? ExtractFromMonikerList(byte[] chunkData, int chunkSize, uint segmentOffset)
    {
        if(chunkSize < 7)
            return null;

        int entryCount = chunkSize / 6;
        if(entryCount == 0)
            return null;

        int bestIdx = 0;
        int bestScore = -1;

        for(int i = 0; i < entryCount; i++)
        {
            ushort vmle_type = BitConverter.ToUInt16(chunkData, 3 + i * 6);
            var displaySize = (DisplaySize)((vmle_type >> 12) & 0x3);
            var vmStyle = (VMStyle)((vmle_type >> 8) & 0xF);
            var displayAr = (DisplayAspectRatio)((vmle_type >> 4) & 0x3);
            var displayClass = (DisplayClass)(vmle_type & 0xF);

            int score = 0;
            if(displaySize == DisplaySize.DS_STANDARD) score += 100;
            if(vmStyle == VMStyle.VMS_ICON) score += 50;
            else if(vmStyle == VMStyle.VMS_TOOL) score += 40;
            if(displayAr == DisplayAspectRatio.DAR_NORMAL) score += 30;
            if(displayClass == DisplayClass.DC_COLOR_4) score += 20;
            else if(displayClass == DisplayClass.DC_COLOR_8) score += 15;

            if(score > bestScore)
            {
                bestScore = score;
                bestIdx = i;
            }
        }

        uint vmle_moniker = BitConverter.ToUInt32(chunkData, 5 + bestIdx * 6);
        ushort chunkHandle = (ushort)(vmle_moniker & 0xFFFF);

        // For now, skip attempting to read from other chunks/blocks
        // Icon extraction is complex and would require additional VM file parsing
        return null;
    }

    byte[]? ExtractFromGString(byte[] chunkData, int chunkSize, uint segmentOffset)
    {
        if(chunkSize < 5)
            return null;

        ushort width = BitConverter.ToUInt16(chunkData, 1);
        ushort height = BitConverter.ToUInt16(chunkData, 3);

        if(width == 0 || height == 0 || width > 512 || height > 512)
            return null;

        try
        {
            int gstringOffset = 5;
            while(gstringOffset < chunkSize)
            {
                byte opcode = chunkData[gstringOffset];
                if(opcode == GR_END_GSTRING)
                    break;

                if(opcode == GR_DRAW_BITMAP && gstringOffset + 7 <= chunkSize)
                {
                    int dataSize = BitConverter.ToUInt16(chunkData, gstringOffset + 5);
                    if(gstringOffset + 7 + dataSize <= chunkSize)
                        return ExtractBitmap(chunkData, gstringOffset + 7, dataSize);
                    break;
                }
                else if(opcode == GR_DRAW_BITMAP_CP && gstringOffset + 3 <= chunkSize)
                {
                    int dataSize = BitConverter.ToUInt16(chunkData, gstringOffset + 1);
                    if(gstringOffset + 3 + dataSize <= chunkSize)
                        return ExtractBitmap(chunkData, gstringOffset + 3, dataSize);
                    break;
                }
                else if(opcode == GSE_BITMAP_SLICE && gstringOffset + 3 <= chunkSize)
                {
                    int sliceSize = BitConverter.ToUInt16(chunkData, gstringOffset + 1);
                    if(gstringOffset + 3 + sliceSize <= chunkSize)
                        return ExtractBitmap(chunkData, gstringOffset + 3, sliceSize - 3);
                    break;
                }
                else
                {
                    break;
                }
            }
        }
        catch
        {
            // Silently fail
        }

        return null;
    }

    byte[]? ExtractBitmap(byte[] data, int offset, int size)
    {
        if(offset + 6 > data.Length)
            return null;

        var bitmap = new Bitmap
        {
            width = BitConverter.ToUInt16(data, offset),
            height = BitConverter.ToUInt16(data, offset + 2),
            compact = data[offset + 4],
            type = data[offset + 5]
        };

        if(bitmap.width == 0 || bitmap.height == 0 || bitmap.width > 512 || bitmap.height > 512)
            return null;

        var bmFormat = (BMFormat)(bitmap.type & BMT_FORMAT_MASK);
        int bitsPerPixel = bmFormat switch
        {
            BMFormat.BMF_MONO => 1,
            BMFormat.BMF_4BIT => 4,
            BMFormat.BMF_8BIT => 8,
            BMFormat.BMF_24BIT => 24,
            _ => 0
        };

        if(bitsPerPixel == 0)
            return null;

        int pixelDataOffset = offset + 6;
        byte[]? paletteData = null;

        // Handle palette if present
        if((bitmap.type & BMT_PALETTE) != 0)
        {
            // Palette is embedded; skip it for now (would need proper parsing)
            return null;
        }

        // Skip mask if present
        if((bitmap.type & BMT_MASK) != 0)
        {
            // Mask scan lines precede color data (1 bpp, word-aligned)
            int maskBytesPerScan = (bitmap.width + 7) / 8;
            maskBytesPerScan = (maskBytesPerScan + 1) & ~1; // word-align
            pixelDataOffset += maskBytesPerScan * bitmap.height;
        }

        try
        {
            // Decode based on format
            byte[] pixelData = DecodeBitmap(data, pixelDataOffset, bitmap, size - (pixelDataOffset - offset));
            if(pixelData == null)
                return null;

            // Convert to RGBA and create image
            return BitmapToRgbaPng(pixelData, bitmap, paletteData);
        }
        catch
        {
            return null;
        }
    }

    byte[]? DecodeBitmap(byte[] data, int offset, Bitmap bitmap, int availableSize)
    {
        if(offset >= data.Length)
            return null;

        int bytesPerPixel = bitmap.type switch
        {
            var x when (x & BMT_FORMAT_MASK) == (byte)BMFormat.BMF_MONO => 1,
            var x when (x & BMT_FORMAT_MASK) == (byte)BMFormat.BMF_4BIT => 4,
            var x when (x & BMT_FORMAT_MASK) == (byte)BMFormat.BMF_8BIT => 8,
            var x when (x & BMT_FORMAT_MASK) == (byte)BMFormat.BMF_24BIT => 24,
            _ => 0
        };

        if(bytesPerPixel == 0)
            return null;

        int scanLineBytes = (bitmap.width * bytesPerPixel + 7) / 8;
        scanLineBytes = (scanLineBytes + 1) & ~1; // word-align

        byte[] result = new byte[scanLineBytes * bitmap.height];

        if((bitmap.compact & 0x7F) == BMC_UNCOMPACTED)
        {
            // Raw uncompressed data
            int copySize = Math.Min(availableSize, result.Length);
            if(offset + copySize > data.Length)
                copySize = data.Length - offset;
            if(copySize > 0)
                Array.Copy(data, offset, result, 0, copySize);
            return result;
        }
        else if((bitmap.compact & 0x7F) == BMC_PACKBITS)
        {
            // PackBits RLE decompression
            return DecompressPackBits(data, offset, availableSize, result.Length);
        }
        else if((bitmap.compact & 0x7F) == BMC_LZG)
        {
            // LZG compression - skip for now
            return null;
        }

        return null;
    }

    byte[]? DecompressPackBits(byte[] data, int offset, int inputSize, int outputSize)
    {
        byte[] result = new byte[outputSize];
        int outIdx = 0;
        int inIdx = offset;
        int endIdx = Math.Min(offset + inputSize, data.Length);

        while(inIdx < endIdx && outIdx < outputSize)
        {
            byte header = data[inIdx++];

            if((header & 0x80) == 0)
            {
                // Literal run
                int count = (header & 0x7F) + 1;
                for(int i = 0; i < count && inIdx < endIdx && outIdx < outputSize; i++)
                {
                    result[outIdx++] = data[inIdx++];
                }
            }
            else
            {
                // Replicated run
                int count = (256 - header) + 1;
                if(inIdx >= endIdx)
                    break;
                byte value = data[inIdx++];
                for(int i = 0; i < count && outIdx < outputSize; i++)
                {
                    result[outIdx++] = value;
                }
            }
        }

        return result;
    }

    byte[]? BitmapToRgbaPng(byte[] pixelData, Bitmap bitmap, byte[]? palette)
    {
        try
        {
            var bmFormat = (BMFormat)(bitmap.type & BMT_FORMAT_MASK);
            int width = bitmap.width;
            int height = bitmap.height;

            // Convert to 24-bit RGB format for ImageMagick
            byte[] rgbData = new byte[width * height * 3];

            int scanLineBytes = (width * (bmFormat switch
            {
                BMFormat.BMF_MONO => 1,
                BMFormat.BMF_4BIT => 4,
                BMFormat.BMF_8BIT => 8,
                BMFormat.BMF_24BIT => 24,
                _ => 8
            }) + 7) / 8;
            scanLineBytes = (scanLineBytes + 1) & ~1;

            for(int y = 0; y < height; y++)
            {
                int scanOffset = y * scanLineBytes;
                int rgbRowOffset = y * width * 3;

                switch(bmFormat)
                {
                    case BMFormat.BMF_MONO:
                        for(int x = 0; x < width; x++)
                        {
                            int byteIdx = scanOffset + (x / 8);
                            int bitIdx = 7 - (x % 8);
                            bool isSet = (pixelData[byteIdx] & (1 << bitIdx)) != 0;
                            byte val = isSet ? (byte)0 : (byte)255;
                            int rgbIdx = rgbRowOffset + x * 3;
                            rgbData[rgbIdx] = val;
                            rgbData[rgbIdx + 1] = val;
                            rgbData[rgbIdx + 2] = val;
                        }
                        break;

                    case BMFormat.BMF_4BIT:
                        for(int x = 0; x < width; x++)
                        {
                            int byteIdx = scanOffset + (x / 2);
                            int nibble = (pixelData[byteIdx] >> ((1 - (x % 2)) * 4)) & 0x0F;
                            var (r, g, b) = GetVgaColor(nibble);
                            int rgbIdx = rgbRowOffset + x * 3;
                            rgbData[rgbIdx] = r;
                            rgbData[rgbIdx + 1] = g;
                            rgbData[rgbIdx + 2] = b;
                        }
                        break;

                    case BMFormat.BMF_8BIT:
                        for(int x = 0; x < width; x++)
                        {
                            int byteIdx = scanOffset + x;
                            byte paletteIdx = pixelData[byteIdx];
                            var (r, g, b) = palette != null && paletteIdx * 3 + 2 < palette.Length
                                ? ((byte)palette[paletteIdx * 3], (byte)palette[paletteIdx * 3 + 1], (byte)palette[paletteIdx * 3 + 2])
                                : GetVgaColor(paletteIdx & 0x0F);
                            int rgbIdx = rgbRowOffset + x * 3;
                            rgbData[rgbIdx] = r;
                            rgbData[rgbIdx + 1] = g;
                            rgbData[rgbIdx + 2] = b;
                        }
                        break;

                    case BMFormat.BMF_24BIT:
                        for(int x = 0; x < width; x++)
                        {
                            int byteIdx = scanOffset + (x * 3);
                            int rgbIdx = rgbRowOffset + x * 3;
                            if(byteIdx + 2 < pixelData.Length)
                            {
                                rgbData[rgbIdx] = pixelData[byteIdx];
                                rgbData[rgbIdx + 1] = pixelData[byteIdx + 1];
                                rgbData[rgbIdx + 2] = pixelData[byteIdx + 2];
                            }
                        }
                        break;
                }
            }

            // Create ImageMagick image from raw data
            using var image = new ImageMagick.MagickImage(rgbData, new ImageMagick.PixelReadSettings((uint)width, (uint)height, ImageMagick.StorageType.Char, "RGB"));
            image.Format = ImageMagick.MagickFormat.Png;
            return image.ToByteArray();
        }
        catch
        {
            return null;
        }
    }

    (byte r, byte g, byte b) GetVgaColor(int idx)
    {
        // Standard VGA 16-color palette
        return idx switch
        {
            0 => (0, 0, 0),              // Black
            1 => (0, 0, 170),            // Blue
            2 => (0, 170, 0),            // Green
            3 => (0, 170, 170),          // Cyan
            4 => (170, 0, 0),            // Red
            5 => (170, 0, 170),          // Magenta
            6 => (170, 85, 0),           // Brown
            7 => (170, 170, 170),        // Light Gray
            8 => (85, 85, 85),           // Dark Gray
            9 => (85, 85, 255),          // Light Blue
            10 => (85, 255, 85),         // Light Green
            11 => (85, 255, 255),        // Light Cyan
            12 => (255, 85, 85),         // Light Red
            13 => (255, 85, 255),        // Light Magenta
            14 => (255, 255, 85),        // Yellow
            15 => (255, 255, 255),       // White
            _ => (0, 0, 0)
        };
    }

    byte[] ResizeIcon(byte[] iconData, int maxSize)
    {
        try
        {
            using var image = new ImageMagick.MagickImage(iconData);
            if(image.Width > maxSize || image.Height > maxSize)
                image.Resize(new ImageMagick.MagickGeometry($"{maxSize}x{maxSize}") { IgnoreAspectRatio = false });
            return image.ToByteArray();
        }
        catch
        {
            return iconData;
        }
    }

    void GenerateInformation()
    {
        if(header == null && header2 == null)
            return;

        var sb = new System.Text.StringBuilder();
        sb.AppendFormat("GEOS executable{0}", isNewHeader ? " v2" : " v1").AppendLine();
        sb.AppendLine();

        if(isNewHeader && header2 != null && appHeader2 != null)
        {
            sb.AppendFormat("Class: {0}", header2.Value.type).AppendLine();
            sb.AppendFormat("Type: {0}", appHeader2.Value.type).AppendLine();
            sb.AppendFormat("Attributes: {0}", appHeader2.Value.attributes).AppendLine();
            sb.AppendFormat("Name: {0}", DecodeCString(header2.Value.name)).AppendLine();
            sb.AppendFormat("Internal name: {0}.{1}", DecodeCString(appHeader2.Value.name).Trim(), DecodeCString(appHeader2.Value.extension).Trim()).AppendLine();
            sb.AppendFormat("Version: {0}.{1} {2}-{3}",
                header2.Value.release.major, header2.Value.release.minor,
                header2.Value.release.change, header2.Value.release.engineering).AppendLine();
            sb.AppendFormat("Copyright: {0}", DecodeCString(header2.Value.copyright)).AppendLine();
            sb.AppendFormat("Info: {0}", DecodeCString(header2.Value.info)).AppendLine();
            sb.AppendFormat("Protocol: {0}.{1}", header2.Value.protocol.major, header2.Value.protocol.minor).AppendLine();
            sb.AppendFormat("Application token: \"{0}\" id {1}", DecodeCString(header2.Value.application.str), header2.Value.application.manufacturer).AppendLine();
            sb.AppendFormat("Token: \"{0}\" id {1}", DecodeCString(header2.Value.token.str), header2.Value.token.manufacturer).AppendLine();
            sb.AppendFormat("Stack size: {0}", appHeader2.Value.stack_size).AppendLine();
            sb.AppendFormat("Segments: {0}", appHeader2.Value.segments).AppendLine();
            sb.AppendFormat("Imports: {0}", appHeader2.Value.imports).AppendLine();
            sb.AppendFormat("Exports: {0}", appHeader2.Value.exports).AppendLine();
        }
        else if(!isNewHeader && header != null && appHeader != null)
        {
            sb.AppendFormat("Class: {0}", header.Value.type).AppendLine();
            sb.AppendFormat("Type: {0}", appHeader.Value.type).AppendLine();
            sb.AppendFormat("Attributes: {0}", appHeader.Value.attributes).AppendLine();
            sb.AppendFormat("Name: {0}", DecodeCString(header.Value.name)).AppendLine();
            sb.AppendFormat("Internal name: {0}.{1}", DecodeCString(appHeader.Value.name).Trim(), DecodeCString(appHeader.Value.extension).Trim()).AppendLine();
            sb.AppendFormat("Version: {0}.{1} {2}-{3}",
                header.Value.release.major, header.Value.release.minor,
                header.Value.release.change, header.Value.release.engineering).AppendLine();
            sb.AppendFormat("Copyright: {0}", DecodeCString(header.Value.copyright)).AppendLine();
            sb.AppendFormat("Info: {0}", DecodeCString(header.Value.info)).AppendLine();
            sb.AppendFormat("Protocol: {0}.{1}", header.Value.protocol.major, header.Value.protocol.minor).AppendLine();
            sb.AppendFormat("Creator token: \"{0}\" id {1}", DecodeCString(header.Value.creator.str), header.Value.creator.manufacturer).AppendLine();
            sb.AppendFormat("Token: \"{0}\" id {1}", DecodeCString(header.Value.token.str), header.Value.token.manufacturer).AppendLine();
            sb.AppendFormat("Stack size: {0}", appHeader.Value.stack_size).AppendLine();
            sb.AppendFormat("Segments: {0}", appHeader.Value.segments).AppendLine();
            sb.AppendFormat("Imports: {0}", appHeader.Value.imports).AppendLine();
            sb.AppendFormat("Exports: {0}", appHeader.Value.exports).AppendLine();
        }

        sb.AppendLine("Imports:");
        foreach(var imp in imports)
            sb.AppendFormat("  {0} proto {1}.{2}", DecodeCString(imp.name).Trim(), imp.protocol.major, imp.protocol.minor).AppendLine();

        sb.AppendLine("Segments:");
        for(int i = 0; i < segments.Length; i++)
        {
            string segName = GetSegmentName(i);
            sb.AppendFormat("  {0}: offset {1} size {2} flags {3}", segName, segments[i].offset, segments[i].length, segments[i].flags).AppendLine();
        }

        Information = sb.ToString();
    }

    string GetSegmentName(int idx)
    {
        if(idx == 1)
            return ".idata";
        if(segments[idx].flags.HasFlag(SegmentFlags.HAF_CODE))
            return ".text";
        if(segments[idx].flags.HasFlag(SegmentFlags.HAF_OBJECT_RESOURCE))
            return ".rsrc";
        if(segments[idx].flags.HasFlag(SegmentFlags.HAF_ZERO_INIT))
            return ".bss";
        if(segments[idx].flags.HasFlag(SegmentFlags.HAF_READ_ONLY))
            return ".rodata";
        return ".data";
    }

    string DecodeCString(byte[] data)
    {
        if(data == null || data.Length == 0)
            return "";
        int nullIdx = Array.IndexOf(data, (byte)0);
        if(nullIdx >= 0)
            return geosEncoding.GetString(data, 0, nullIdx);
        return geosEncoding.GetString(data);
    }

    static T ByteArrayToStructure<T>(byte[] buffer) where T : struct
    {
        IntPtr ptr = Marshal.AllocHGlobal(buffer.Length);
        try
        {
            Marshal.Copy(buffer, 0, ptr, buffer.Length);
            return (T)Marshal.PtrToStructure(ptr, typeof(T))!;
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }
}
