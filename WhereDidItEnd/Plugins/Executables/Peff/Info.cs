using System.Text;

namespace WhereDidItEnd.Plugins.Executables.Peff;

public static class Info
{
    public static string Build(PEFF peff)
    {
        var                  sb     = new StringBuilder();
        PeffContainerHeader? header = peff.Header;

        if(header == null) return "";

        sb.AppendLine("Preferred Executable Format (PEFF):");
        sb.AppendFormat("\tArchitecture: {0}", header.Architecture).AppendLine();

        if(!string.IsNullOrEmpty(peff.OperatingSystem))
            sb.AppendFormat("\tOperating system: {0}", peff.OperatingSystem).AppendLine();

        sb.AppendFormat("\tFormat version: {0}",     header.FormatVersion).AppendLine();
        sb.AppendFormat("\tTimestamp: {0}",          header.DateTimeStamp).AppendLine();
        sb.AppendFormat("\tDefinition version: {0}", header.OldDefinitionVersion).AppendLine();

        sb.AppendFormat("\tImplementation version: {0}..{1}", header.OldImplementationVersion, header.CurrentVersion)
          .AppendLine();

        sb.AppendFormat("\tSections: {0} total, {1} instantiated", header.SectionCount, header.InstantiatedSectionCount)
          .AppendLine();

        foreach(PeffSection section in peff.Sections)
        {
            sb.AppendFormat("\tSection {0}:", section.Index).AppendLine();
            sb.AppendFormat("\t\tName: {0}", string.IsNullOrEmpty(section.Name) ? "(none)" : section.Name).AppendLine();
            sb.AppendFormat("\t\tKind: {0}", section.Kind).AppendLine();
            sb.AppendFormat("\t\tShare kind: {0}", section.ShareKind).AppendLine();
            sb.AppendFormat("\t\tDefault address: 0x{0:X8}", section.DefaultAddress).AppendLine();
            sb.AppendFormat("\t\tTotal length: {0} bytes", section.TotalLength).AppendLine();
            sb.AppendFormat("\t\tUnpacked length: {0} bytes", section.UnpackedLength).AppendLine();

            sb.AppendFormat("\t\tContainer range: offset {0}, {1} bytes",
                            section.ContainerOffset,
                            section.ContainerLength)
              .AppendLine();

            sb.AppendFormat("\t\tAlignment: 2^{0}", section.Alignment).AppendLine();
        }

        if(peff.Loader != null) AppendLoader(sb, peff.Loader);

        foreach(PeffOverlay overlay in peff.Overlays)
            sb.AppendFormat("\tOverlay: offset {0}, {1} bytes", overlay.Offset, overlay.Size).AppendLine();

        if(peff.Strings.Count > 0)
            sb.AppendFormat("\tPrintable strings: {0}", string.Join(", ", peff.Strings.Take(40))).AppendLine();

        return sb.ToString();
    }

    static void AppendLoader(StringBuilder sb, PeffLoaderInfo loader)
    {
        sb.AppendLine("\tLoader:");

        sb.AppendFormat("\t\tMain symbol: section {0}, offset 0x{1:X8}", loader.MainSection, loader.MainOffset)
          .AppendLine();

        sb.AppendFormat("\t\tInit routine: section {0}, offset 0x{1:X8}", loader.InitSection, loader.InitOffset)
          .AppendLine();

        sb.AppendFormat("\t\tTerm routine: section {0}, offset 0x{1:X8}", loader.TermSection, loader.TermOffset)
          .AppendLine();

        sb.AppendFormat("\t\tImported libraries: {0}",  loader.ImportedLibraries.Count).AppendLine();
        sb.AppendFormat("\t\tImported symbols: {0}",    loader.ImportedSymbols.Count).AppendLine();
        sb.AppendFormat("\t\tRelocation sections: {0}", loader.RelocationHeaders.Count).AppendLine();
        sb.AppendFormat("\t\tRelocation chunks: {0}",   loader.RelocationChunks.Count).AppendLine();
        sb.AppendFormat("\t\tExport hash slots: {0}",   loader.ExportHashSlots.Count).AppendLine();
        sb.AppendFormat("\t\tExported symbols: {0}",    loader.ExportedSymbols.Count).AppendLine();

        foreach(PeffImportedLibrary library in loader.ImportedLibraries)
        {
            sb.AppendFormat("\t\tLibrary: {0}, symbols {1}..{2}, implementation {3}..{4}{5}{6}",
                            library.Name,
                            library.FirstImportedSymbol,
                            library.FirstImportedSymbol + library.ImportedSymbolCount,
                            library.OldImplementationVersion,
                            library.CurrentVersion,
                            library.Weak ? ", weak" : "",
                            library.InitializeBefore ? ", initialize before" : "")
              .AppendLine();
        }

        foreach(PeffImportedSymbol symbol in loader.ImportedSymbols.Take(100))
        {
            sb.AppendFormat("\t\tImport {0}: {1} ({2}) from {3}{4}",
                            symbol.Index,
                            symbol.Name,
                            symbol.SymbolClass,
                            symbol.Library ?? "(unknown)",
                            symbol.Weak ? ", weak" : "")
              .AppendLine();
        }

        foreach(PeffExportedSymbol symbol in loader.ExportedSymbols.Take(100))
        {
            sb.AppendFormat("\t\tExport {0}: {1} ({2}), section {3}, value 0x{4:X8}, hash 0x{5:X8}",
                            symbol.Index,
                            symbol.Name,
                            symbol.SymbolClass,
                            symbol.SectionIndex,
                            symbol.SymbolValue,
                            symbol.HashWord)
              .AppendLine();
        }

        foreach(PeffRelocationHeader relocation in loader.RelocationHeaders)
        {
            sb.AppendFormat("\t\tRelocations {0}: section {1}, first chunk {2}, chunks {3}",
                            relocation.Index,
                            relocation.SectionIndex,
                            relocation.FirstRelocationOffset,
                            relocation.RelocationChunkCount)
              .AppendLine();
        }

        if(loader.LoaderStrings.Count > 0)
            sb.AppendFormat("\t\tLoader strings: {0}", string.Join(", ", loader.LoaderStrings.Take(80))).AppendLine();
    }
}