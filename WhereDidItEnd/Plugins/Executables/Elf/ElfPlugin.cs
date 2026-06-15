namespace WhereDidItEnd.Plugins.Executables.Elf;

public sealed class ElfPlugin : IPlugin
{
    public string Name => "ELF Plugin";

    public Guid UniqueId => new("550e8400-e29b-41d4-a716-446655440010");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            // Quick magic-byte check before parsing
            var magic = new byte[4];

            using(FileStream fs = File.OpenRead(filePath))
            {
                if(fs.Read(magic, 0, 4) != 4) return null;
            }

            // ELF magic: 0x7F, 'E', 'L', 'F'
            if(magic[0] != 0x7F || magic[1] != 0x45 || magic[2] != 0x4C || magic[3] != 0x46) return null;

            ELF? elf = await Task.Run(() =>
                                      {
                                          try
                                          {
                                              return new ELF(filePath);
                                          }
                                          catch
                                          {
                                              return null;
                                          }
                                      },
                                      cancellationToken);

            if(elf == null || !elf.Recognized) return null;

            return new PluginAnalysisResult(true, null, null, BuildInformation(elf), BuildType(elf), GetMimeType(elf));
        }
        catch
        {
            return null;
        }
    }

    private static string BuildType(ELF elf)
    {
        var parts = new List<string>
        {
            elf.Type
        };

        if(elf.HasDebugInfo) parts.Add("with debug_info");

        if(elf.IsStripped)
            parts.Add("stripped");
        else
            parts.Add("not stripped");

        if(elf.NoSectionHeader) parts.Add("no section header");

        return string.Join(", ", parts);
    }

    private static string BuildInformation(ELF elf)
    {
        var parts = new List<string>();

        if(elf.Architectures.Any()) parts.Add($"Architecture: {string.Join(", ", elf.Architectures)}");

        if(!string.IsNullOrEmpty(elf.RequiredOperatingSystem.Name))
            parts.Add($"OS: {elf.RequiredOperatingSystem.Name}");

        if(elf.HasDebugInfo) parts.Add("Debug info: present");

        if(elf.IsStripped)
            parts.Add("Symbols: stripped");
        else
            parts.Add("Symbols: not stripped");

        if(elf.NoSectionHeader) parts.Add("Section headers: absent");

        if(elf.Segments.Any()) parts.Add($"Segments: {elf.Segments.Count()}");

        // Add symbol table information
        var symbols = elf.Symbols.ToList();

        if(symbols.Count > 0)
        {
            parts.Add($"Symbol table entries: {symbols.Count}");

            var namedSymbols = symbols.Where(s => !string.IsNullOrEmpty(s.Name)).ToList();
            if(namedSymbols.Count > 0) parts.Add($"Symbols: {string.Join(", ", namedSymbols.Select(s => s.Name))}");
        }

        if(!string.IsNullOrEmpty(elf.Information)) parts.Add(elf.Information);

        return string.Join(", ", parts);
    }

    private static string GetMimeType(ELF elf)
    {
        // Derive MIME type from ELF type
        return elf.Type switch
               {
                   var t when t.Contains("executable")    => "application/x-executable",
                   var t when t.Contains("shared object") => "application/x-sharedlib",
                   var t when t.Contains("relocatable")   => "application/x-object",
                   var t when t.Contains("core")          => "application/x-coredump",
                   _                                      => "application/x-elf"
               };
    }
}