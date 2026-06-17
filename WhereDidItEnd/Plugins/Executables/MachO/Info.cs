using System.Text;
using WhereDidItEnd.Plugins.Executables.Shared;

namespace WhereDidItEnd.Plugins.Executables.MachO;

public static class Info
{
    public static string Build(MachO macho)
    {
        var sb = new StringBuilder();

        sb.AppendLine("Mach-O executable:");
        sb.AppendFormat("\tFile type: {0}", macho.Type).AppendLine();

        if(macho.Architectures.Count > 0)
            sb.AppendFormat("\tArchitectures: {0}", string.Join(", ", macho.Architectures)).AppendLine();

        if(!string.IsNullOrEmpty(macho.OperatingSystem))
            sb.AppendFormat("\tOperating system: {0}", macho.OperatingSystem).AppendLine();

        sb.AppendFormat("\tSlices: {0}", macho.Slices.Count).AppendLine();
        sb.AppendFormat("\tSegments: {0}", macho.Segments.Count).AppendLine();
        sb.AppendFormat("\tImports: {0}", macho.Imports.Count).AppendLine();
        sb.AppendFormat("\tExports: {0}", macho.Exports.Count).AppendLine();
        sb.AppendFormat("\tStrings: {0}", macho.Strings.Count).AppendLine();

        if(macho.Overlays.Count > 0)
            sb.AppendFormat("\tOverlays: {0}", macho.Overlays.Count).AppendLine();

        foreach(MachOSlice slice in macho.Slices)
        {
            sb.AppendFormat("\tSlice {0}:", slice.Index).AppendLine();
            sb.AppendFormat("\t\tKind: {0}", slice.Kind).AppendLine();
            sb.AppendFormat("\t\tArchitecture: {0}", slice.ArchitectureName).AppendLine();
            sb.AppendFormat("\t\tCPU type: 0x{0:X8}", slice.CpuType).AppendLine();
            sb.AppendFormat("\t\tCPU subtype: {0}", slice.CpuSubtype).AppendLine();
            sb.AppendFormat("\t\tFile type: {0}", slice.FileTypeDescription).AppendLine();
            if(!string.IsNullOrEmpty(DescribeFlags(slice.Flags)))
                sb.AppendFormat("\t\tFlags: <{0}>", DescribeFlags(slice.Flags)).AppendLine();
            if(slice.EntryPoint != 0) sb.AppendFormat("\t\tEntry point: 0x{0:X}", slice.EntryPoint).AppendLine();

            if(!string.IsNullOrEmpty(slice.OperatingSystem))
                sb.AppendFormat("\t\tOperating system: {0}", slice.OperatingSystem).AppendLine();

            if(!string.IsNullOrEmpty(slice.DynamicLinker))
                sb.AppendFormat("\t\tDynamic linker: {0}", slice.DynamicLinker).AppendLine();

            if(!string.IsNullOrEmpty(slice.InstallName))
                sb.AppendFormat("\t\tInstall name: {0}", slice.InstallName).AppendLine();

            if(!string.IsNullOrEmpty(slice.MinimumVersion))
                sb.AppendFormat("\t\tMinimum version: {0}", slice.MinimumVersion).AppendLine();

            if(!string.IsNullOrEmpty(slice.SDKVersion))
                sb.AppendFormat("\t\tSDK version: {0}", slice.SDKVersion).AppendLine();

            sb.AppendFormat("\t\tSegments: {0}", slice.Segments.Count).AppendLine();
            sb.AppendFormat("\t\tImports: {0}", slice.Imports.Count).AppendLine();
            sb.AppendFormat("\t\tExports: {0}", slice.Exports.Count).AppendLine();
            sb.AppendFormat("\t\tStrings: {0}", slice.Strings.Count).AppendLine();

            if(slice.Libraries.Count > 0)
                sb.AppendFormat("\t\tLibraries: {0}", string.Join(", ", slice.Libraries)).AppendLine();

            foreach(MachOSegment segment in slice.Segments)
            {
                sb.AppendFormat("\t\tSegment: {0}, file offset {1}, file size {2}, vmaddr 0x{3:X}, vmsize 0x{4:X}",
                                segment.Name,
                                segment.FileOffset,
                                segment.FileSize,
                                segment.VmAddress,
                                segment.VmSize)
                  .AppendLine();

                foreach(MachOSection section in segment.Sections)
                {
                    sb.AppendFormat("\t\t\tSection: {0},{1}, offset {2}, size {3}",
                                    section.SegmentName,
                                    section.SectionName,
                                    section.Offset,
                                    section.Size)
                      .AppendLine();
                }
            }

            if(slice.Imports.Count > 0)
                sb.AppendFormat("\t\tImported symbols: {0}", string.Join(", ", slice.Imports.Take(40))).AppendLine();

            if(slice.Exports.Count > 0)
                sb.AppendFormat("\t\tExported symbols: {0}", string.Join(", ", slice.Exports.Take(40))).AppendLine();

            if(slice.Strings.Count > 0)
                sb.AppendFormat("\t\tPrintable strings: {0}", string.Join(", ", slice.Strings.Take(40))).AppendLine();
        }

        return sb.ToString();
    }

    static string DescribeFlags(uint flags)
    {
        var names = new List<string>();

        if((flags & 0x00000001) != 0) names.Add("NOUNDEFS");
        if((flags & 0x00000002) != 0) names.Add("INCRLINK");
        if((flags & 0x00000004) != 0) names.Add("DYLDLINK");
        if((flags & 0x00000008) != 0) names.Add("BINDATLOAD");
        if((flags & 0x00000010) != 0) names.Add("PREBOUND");
        if((flags & 0x00000020) != 0) names.Add("SPLIT_SEGS");
        if((flags & 0x00000040) != 0) names.Add("LAZY_INIT");
        if((flags & 0x00000080) != 0) names.Add("TWOLEVEL");
        if((flags & 0x00000100) != 0) names.Add("FORCE_FLAT");
        if((flags & 0x00000200) != 0) names.Add("NOMULTIDEFS");
        if((flags & 0x00000400) != 0) names.Add("NOFIXPREBINDING");
        if((flags & 0x00000800) != 0) names.Add("PREBINDABLE");
        if((flags & 0x00001000) != 0) names.Add("ALLMODSBOUND");
        if((flags & 0x00002000) != 0) names.Add("SUBSECTIONS_VIA_SYMBOLS");
        if((flags & 0x00004000) != 0) names.Add("CANONICAL");
        if((flags & 0x00008000) != 0) names.Add("WEAK_DEFINES");
        if((flags & 0x00010000) != 0) names.Add("BINDS_TO_WEAK");
        if((flags & 0x00020000) != 0) names.Add("ALLOW_STACK_EXECUTION");
        if((flags & 0x00040000) != 0) names.Add("ROOT_SAFE");
        if((flags & 0x00080000) != 0) names.Add("SETUID_SAFE");
        if((flags & 0x00100000) != 0) names.Add("NO_REEXPORTED_DYLIBS");
        if((flags & 0x00200000) != 0) names.Add("PIE");
        if((flags & 0x00400000) != 0) names.Add("DEAD_STRIPPABLE_DYLIB");
        if((flags & 0x00800000) != 0) names.Add("HAS_TLV_DESCRIPTORS");
        if((flags & 0x01000000) != 0) names.Add("NO_HEAP_EXECUTION");
        if((flags & 0x02000000) != 0) names.Add("APP_EXTENSION_SAFE");
        if((flags & 0x04000000) != 0) names.Add("NLIST_OUTOFSYNC_WITH_DYLDINFO");
        if((flags & 0x08000000) != 0) names.Add("SIM_SUPPORT");
        if((flags & 0x80000000) != 0) names.Add("DYLIB_IN_CACHE");

        return string.Join("|", names);
    }
}
