using BeOsIconHelper = WhereDidItEnd.Plugins.Executables.BeOS.IconHelper;
using BeOsResources = WhereDidItEnd.Plugins.Executables.BeOS.Resources;
using ResourceTypeBlock = WhereDidItEnd.Plugins.Executables.BeOS.ResourceTypeBlock;

namespace WhereDidItEnd.Plugins.Executables.Elf;

sealed class ElfPlugin : IPlugin
{
    public string Name => "ELF Plugin";

    public Guid UniqueId => new("550e8400-e29b-41d4-a716-446655440010");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            // Quick magic-byte check before parsing
            var magic = new byte[4];

            await using(FileStream fs = File.OpenRead(filePath))
            {
                if(await fs.ReadAsync(magic, 0, 4, cancellationToken) != 4) return null;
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

            if(elf is not { Recognized: true }) return null;

            byte[]? thumbnail = null;
            byte[]? icon      = null;

            // Extract BeOS icon and thumbnail if this is a BeOS ELF
            if(elf.RequiredOperatingSystem.Name == "BeOS")
            {
                (thumbnail, icon) = await ExtractBeOsIconsAsync(filePath, cancellationToken);

                // Use fallback BeOS icons if none were extracted from resources
                if(thumbnail == null && icon == null)
                    (thumbnail, icon) = await BeOsIconHelper.LoadBeOsFallbackIconsAsync(cancellationToken);
            }

            return new PluginAnalysisResult(true,
                                            thumbnail,
                                            icon,
                                            BuildInformation(elf),
                                            BuildType(elf),
                                            GetMimeType(elf));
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

        parts.Add(elf.IsStripped ? "stripped" : "not stripped");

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

        parts.Add(elf.IsStripped ? "Symbols: stripped" : "Symbols: not stripped");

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

    private static async Task<(byte[]? thumbnail, byte[]? icon)> ExtractBeOsIconsAsync(
        string filePath, CancellationToken cancellationToken)
    {
        try
        {
            return await Task.Run(() =>
                                  {
                                      try
                                      {
                                          using FileStream fs       = File.OpenRead(filePath);
                                          var              fileData = new byte[fs.Length];
                                          fs.ReadExactly(fileData, 0, fileData.Length);

                                          byte[]? iconData = FindAndExtractBeOsResourcesData(fileData);

                                          if(iconData == null) return (null, null);

                                          ResourceTypeBlock[]? resources = BeOsResources.Decode(iconData);

                                          return resources != null
                                                     ? BeOsIconHelper.ExtractIconsFromResources(resources)
                                                     : (null, null);
                                      }
                                      catch
                                      {
                                          return (null, null);
                                      }
                                  },
                                  cancellationToken);
        }
        catch
        {
            return (null, null);
        }
    }

    private static byte[]? FindAndExtractBeOsResourcesData(byte[] fileData)
    {
        const int resourceMagic = 0x444F1000;

        for(int i = fileData.Length - 8; i >= 0; i--)
        {
            var magic = BitConverter.ToUInt32(fileData, i);

            if(magic != resourceMagic) continue;

            var resourceData = new byte[fileData.Length - i];
            Array.Copy(fileData, i, resourceData, 0, resourceData.Length);

            return resourceData;
        }

        return null;
    }
}
