using System.Text;

namespace WhereDidItEnd.Plugins.Ole;

internal static class OlePropertySetParser
{
    public static void ApplyProperties(byte[] data, LegacyWordMetadata metadata, bool isDocumentSummary)
    {
        if(data.Length < 48)
            return;

        ushort byteOrder = BitConverter.ToUInt16(data, 0);

        if(byteOrder != 0xFFFE)
            return;

        uint numSections = BitConverter.ToUInt32(data, 0x10);
        if(numSections < 1)
            return;

        int sectionOffset = (int)BitConverter.ToUInt32(data, 0x1C);
        if(sectionOffset < 0 || sectionOffset >= data.Length)
            return;

        ParseSection(data, sectionOffset, metadata, isDocumentSummary);
    }

    private static void ParseSection(byte[] data, int sectionOffset, LegacyWordMetadata metadata, bool isDocumentSummary)
    {
        if(sectionOffset + 8 > data.Length)
            return;

        uint numProperties = BitConverter.ToUInt32(data, sectionOffset + 4);

        for(uint index = 0; index < numProperties; index++)
        {
            int propertyListOffset = sectionOffset + 8 + (int)index * 8;

            if(propertyListOffset + 8 > data.Length)
                break;

            uint propertyId     = BitConverter.ToUInt32(data, propertyListOffset);
            int  propertyOffset = sectionOffset + (int)BitConverter.ToUInt32(data, propertyListOffset + 4);

            if(propertyOffset + 4 > data.Length)
                continue;

            ApplyProperty(data, propertyOffset, propertyId, metadata, isDocumentSummary);
        }
    }

    private static void ApplyProperty(byte[] data, int offset, uint propertyId, LegacyWordMetadata metadata,
                                      bool isDocumentSummary)
    {
        uint type = BitConverter.ToUInt32(data, offset);

        string? stringValue = TryReadString(data, offset, type);

        if(!string.IsNullOrWhiteSpace(stringValue))
        {
            if(isDocumentSummary)
            {
                switch(propertyId)
                {
                    case 2:
                        metadata.Category = stringValue;
                        return;
                    case 14:
                        metadata.Manager = stringValue;
                        return;
                    case 15:
                        metadata.Company = stringValue;
                        return;
                }
            }
            else
            {
                switch(propertyId)
                {
                    case 2:
                        metadata.Title = stringValue;
                        return;
                    case 3:
                        metadata.Subject = stringValue;
                        return;
                    case 4:
                        metadata.Author = stringValue;
                        return;
                    case 5:
                        metadata.Keywords = stringValue;
                        return;
                    case 6:
                        metadata.Comments = stringValue;
                        return;
                    case 7:
                        metadata.Template = stringValue;
                        return;
                    case 8:
                        metadata.LastAuthor = stringValue;
                        return;
                    case 9:
                        metadata.Revision = stringValue;
                        return;
                    case 18:
                        metadata.ApplicationName = stringValue;
                        return;
                }
            }
        }

        int? intValue = TryReadInt32(data, offset, type);

        if(intValue.HasValue && !isDocumentSummary)
        {
            switch(propertyId)
            {
                case 14:
                    metadata.PageCount = intValue.Value;
                    return;
                case 15:
                    metadata.WordCount = intValue.Value;
                    return;
                case 16:
                    metadata.CharacterCount = intValue.Value;
                    return;
            }
        }

        DateTime? fileTimeValue = TryReadFileTime(data, offset, type);

        if(fileTimeValue.HasValue && !isDocumentSummary)
        {
            switch(propertyId)
            {
                case 12:
                    metadata.CreatedUtc = fileTimeValue.Value;
                    return;
                case 13:
                    metadata.LastSavedUtc = fileTimeValue.Value;
                    return;
            }
        }
    }

    private static string? TryReadString(byte[] data, int offset, uint type)
    {
        if(offset + 8 > data.Length)
            return null;

        if(type == 0x1E)
        {
            uint count = BitConverter.ToUInt32(data, offset + 4);
            int  bytes = (int)Math.Min((count == 0 ? 0 : count - 1) * 2, data.Length - offset - 8);

            if(bytes <= 0)
                return null;

            return Encoding.Unicode.GetString(data, offset + 8, bytes).TrimEnd('\0').Trim();
        }

        if(type == 0x1F)
        {
            uint count = BitConverter.ToUInt32(data, offset + 4);
            int  bytes = (int)Math.Min(count == 0 ? 0 : count - 1, data.Length - offset - 8);

            if(bytes <= 0)
                return null;

            return Encoding.Latin1.GetString(data, offset + 8, bytes).TrimEnd('\0').Trim();
        }

        return null;
    }

    private static int? TryReadInt32(byte[] data, int offset, uint type)
    {
        return type == 0x03 && offset + 8 <= data.Length ? BitConverter.ToInt32(data, offset + 4) : null;
    }

    private static DateTime? TryReadFileTime(byte[] data, int offset, uint type)
    {
        if(type != 0x40 || offset + 12 > data.Length)
            return null;

        long fileTime = BitConverter.ToInt64(data, offset + 4);

        if(fileTime <= 0)
            return null;

        try
        {
            return DateTime.FromFileTimeUtc(fileTime);
        }
        catch
        {
            return null;
        }
    }
}
