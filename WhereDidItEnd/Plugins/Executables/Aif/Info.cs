using System.Text;
using WhereDidItEnd.Plugins.Executables.Shared;

namespace WhereDidItEnd.Plugins.Executables.Aif;

public static class Info
{
    public static string Build(AIF aif)
    {
        var sb = new StringBuilder();

        sb.AppendLine("RISC OS AIF executable:");

        if(aif.EntryPoint is not null)
            sb.AppendFormat("\tEntry point: 0x{0:X8}", aif.EntryPoint.Value).AppendLine();

        if(aif.ExitRoutine is not null)
            sb.AppendFormat("\tExit routine: 0x{0:X8}", aif.ExitRoutine.Value).AppendLine();

        if(aif.LoadAddress is not null)
            sb.AppendFormat("\tLoad address: 0x{0:X8}", aif.LoadAddress.Value).AppendLine();

        if(aif.ImageLength is not null)
            sb.AppendFormat("\tDeclared image length: {0} bytes", aif.ImageLength.Value).AppendLine();

        if(aif.HeaderPayloadLength is not null)
            sb.AppendFormat("\tDeclared payload length: {0} bytes", aif.HeaderPayloadLength.Value).AppendLine();

        sb.AppendFormat("\tSegments: {0}", aif.Segments.Count).AppendLine();
        sb.AppendFormat("\tOverlays: {0}", aif.Overlays.Count).AppendLine();
        sb.AppendFormat("\tImports: {0}", aif.Imports.Count).AppendLine();
        sb.AppendFormat("\tExports: {0}", aif.Exports.Count).AppendLine();

        foreach(Segment segment in aif.Segments)
        {
            sb.AppendFormat("\tSegment: offset {0}, {1} bytes, {2}, flags {3}",
                            segment.Offset,
                            segment.Size,
                            segment.Name,
                            segment.Flags)
              .AppendLine();
        }

        foreach(AifRegion overlay in aif.Overlays)
            sb.AppendFormat("\tOverlay: offset {0}, {1} bytes", overlay.Offset, overlay.Size).AppendLine();

        if(aif.Imports.Count > 0)
            sb.AppendFormat("\tImports: {0}", string.Join(", ", aif.Imports.Take(40))).AppendLine();

        if(aif.Exports.Count > 0)
            sb.AppendFormat("\tExports: {0}", string.Join(", ", aif.Exports.Take(40))).AppendLine();

        if(aif.Strings.Count > 0)
            sb.AppendFormat("\tStrings: {0}", string.Join(", ", aif.Strings.Take(40))).AppendLine();

        return sb.ToString();
    }
}
