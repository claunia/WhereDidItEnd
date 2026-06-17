using System.Buffers.Binary;
using System.Text;
using ImageMagick;

namespace WhereDidItEnd.Helpers;

internal static class IcnsHelper
{
    public static byte[]? ExtractLargestIcnsImage(byte[] icnsData)
    {
        try
        {
            if(icnsData.Length < 8) return null;
            if(!icnsData.AsSpan(0, 4).SequenceEqual("icns"u8)) return null;

            uint totalLength = BinaryPrimitives.ReadUInt32BigEndian(icnsData.AsSpan(4, 4));
            if(totalLength > (uint)icnsData.Length || totalLength < 8) return null;

            byte[]? bestIcon = null;
            ulong   bestArea = 0;

            int offset = 8;
            while(offset + 8 <= totalLength)
            {
                ReadOnlySpan<byte> block = icnsData.AsSpan(offset);
                string blockType = Encoding.ASCII.GetString(block[..4]);
                uint   blockSize = BinaryPrimitives.ReadUInt32BigEndian(block.Slice(4, 4));

                if(blockSize < 8 || offset + blockSize > totalLength) break;

                byte[]? icon = TryDecodeIcnsBlock(blockType, block.Slice(8, (int)blockSize - 8).ToArray());
                if(icon != null)
                {
                    try
                    {
                        using var image = new MagickImage(icon);
                        ulong area = (ulong)image.Width * (ulong)image.Height;

                        if(area > bestArea)
                        {
                            bestArea = area;
                            bestIcon = icon;
                        }
                    }
                    catch
                    {
                        // Ignore decoded data that ImageMagick cannot read back.
                    }
                }

                offset += (int)blockSize;
            }

            return bestIcon;
        }
        catch
        {
            return null;
        }
    }

    private static byte[]? TryDecodeIcnsBlock(string blockType, byte[] blockData)
    {
        if(!IsImageBlock(blockType)) return null;

        try
        {
            using var image = new MagickImage(blockData);
            using var ms    = new MemoryStream();
            image.Write(ms, MagickFormat.Png);

            return ms.ToArray();
        }
        catch
        {
            return null;
        }
    }

    private static bool IsImageBlock(string blockType) =>
        blockType is "ic07" or "ic08" or "ic09" or "ic10" or "ic11" or "ic12" or "ic13" or "ic14" or "icp4" or
            "icp5" or "icp6";
}
