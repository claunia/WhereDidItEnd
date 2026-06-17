using System.Text;

namespace WhereDidItEnd.Plugins.Executables.Hunk;

public static class Info
{
    public static string Build(Hunk hunk)
    {
        var         sb     = new StringBuilder();
        HunkHeader? header = hunk.Header;

        if(header == null) return "";

        sb.AppendLine("AmigaDOS loadseg executable:");
        sb.AppendFormat("\tArchitecture: {0}",    string.Join(", ", hunk.Architectures)).AppendLine();
        sb.AppendFormat("\tHunk table size: {0}", header.TableSize).AppendLine();
        sb.AppendFormat("\tHunks: {0}..{1}",      header.FirstHunk, header.LastHunk).AppendLine();

        if(header.ResidentLibraries.Count > 0)
            sb.AppendFormat("\tResident libraries: {0}", string.Join(", ", header.ResidentLibraries)).AppendLine();

        foreach(HunkSizeEntry size in header.Sizes)
        {
            sb.AppendFormat("\tHunk {0}: {1} bytes, {2}", size.Index, size.SizeBytes, size.MemoryFlags).AppendLine();

            if(size.ExplicitMemoryFlags != null)
                sb.AppendFormat("\t\tExplicit memory flags: 0x{0:X8}", size.ExplicitMemoryFlags).AppendLine();
        }

        sb.AppendFormat("\tSegments: {0}", hunk.HunkSegments.Count).AppendLine();

        foreach(HunkSegment segment in hunk.HunkSegments)
        {
            sb.AppendFormat("\t\tHunk {0}: {1}, file offset {2}, file size {3}, memory size {4}, {5}",
                            segment.HunkIndex,
                            segment.Kind,
                            segment.Offset,
                            segment.FileSize,
                            segment.MemorySize,
                            segment.MemoryFlags)
              .AppendLine();
        }

        sb.AppendFormat("\tRelocations: {0}", hunk.Relocations.Sum(r => r.Groups.Sum(g => g.Offsets.Count)))
          .AppendLine();

        foreach(HunkRelocationBlock relocation in hunk.Relocations)
        {
            sb.AppendFormat("\t\t{0} for hunk {1}: {2} target groups",
                            relocation.Kind,
                            relocation.SourceHunk,
                            relocation.Groups.Count)
              .AppendLine();
        }

        if(hunk.Symbols.Count > 0)
        {
            sb.AppendFormat("\tSymbols: {0}", hunk.Symbols.Count).AppendLine();

            foreach(HunkSymbol symbol in hunk.Symbols.Take(100))
            {
                sb.AppendFormat("\t\t{0}: hunk {1}, offset 0x{2:X8}", symbol.Name, symbol.HunkIndex, symbol.Value)
                  .AppendLine();
            }
        }

        if(hunk.DebugBlocks.Count > 0)
        {
            sb.AppendFormat("\tDebug blocks: {0}", hunk.DebugBlocks.Count).AppendLine();

            foreach(HunkDebugBlock debug in hunk.DebugBlocks)
            {
                sb.AppendFormat("\t\tHunk {0}: offset {1}, {2} bytes", debug.HunkIndex, debug.Offset, debug.Size)
                  .AppendLine();
            }
        }

        if(hunk.Overlays.Count > 0)
        {
            sb.AppendFormat("\tOverlays: {0}", hunk.Overlays.Count).AppendLine();

            foreach(HunkOverlay overlay in hunk.Overlays)
                sb.AppendFormat("\t\tOffset {0}, {1} bytes", overlay.Offset, overlay.Size).AppendLine();
        }

        if(hunk.UnitNames.Count > 0)
            sb.AppendFormat("\tUnit names: {0}", string.Join(", ", hunk.UnitNames.Select(u => u.Name))).AppendLine();

        if(hunk.Strings.Count > 0)
            sb.AppendFormat("\tPrintable strings: {0}", string.Join(", ", hunk.Strings.Take(40))).AppendLine();

        return sb.ToString();
    }
}