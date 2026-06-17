using Avalonia.Platform;

namespace WhereDidItEnd.Plugins.Executables.Peff;

public sealed class PeffPlugin : IPlugin
{
    public string Name => "PEFF Plugin";

    public Guid UniqueId => new("550e8400-e29b-41d4-a716-446655440023");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            var magic = new byte[8];

            await using(FileStream fs = File.OpenRead(filePath))
            {
                if(await fs.ReadAsync(magic, cancellationToken) != magic.Length) return null;
            }

            if(magic[0] != 'J' ||
               magic[1] != 'o' ||
               magic[2] != 'y' ||
               magic[3] != '!' ||
               magic[4] != 'p' ||
               magic[5] != 'e' ||
               magic[6] != 'f' ||
               magic[7] != 'f')
                return null;

            PEFF? peff = await Task.Run(() =>
                                        {
                                            try
                                            {
                                                return new PEFF(filePath);
                                            }
                                            catch
                                            {
                                                return null;
                                            }
                                        },
                                        cancellationToken);

            if(peff is not { Recognized: true }) return null;

            byte[]? icon = peff.OperatingSystem == "BeOS" ? await LoadBeOsFallbackIconAsync(cancellationToken) : null;

            return new PluginAnalysisResult(true,
                                            icon,
                                            icon,
                                            BuildInformation(peff),
                                            BuildType(peff),
                                            "application/x-pef");
        }
        catch
        {
            return null;
        }
    }

    static string BuildType(PEFF peff)
    {
        string architecture = peff.Header?.Architecture ?? "";

        return string.IsNullOrEmpty(architecture)
                   ? "Preferred Executable Format (PEFF)"
                   : $"Preferred Executable Format (PEFF), {architecture}";
    }

    static string BuildInformation(PEFF peff)
    {
        var parts = new List<string>();

        if(peff.Architectures.Count > 0) parts.Add($"Architecture: {string.Join(", ", peff.Architectures)}");
        if(!string.IsNullOrEmpty(peff.OperatingSystem)) parts.Add($"OS: {peff.OperatingSystem}");
        parts.Add($"Sections: {peff.Sections.Count}");
        parts.Add($"Segments: {peff.Segments.Count}");

        if(peff.Loader != null)
        {
            parts.Add($"Imports: {peff.Loader.ImportedSymbols.Count}");
            parts.Add($"Exports: {peff.Loader.ExportedSymbols.Count}");
            parts.Add($"Relocation sections: {peff.Loader.RelocationHeaders.Count}");

            if(peff.Loader.ImportedLibraries.Count > 0)
                parts.Add($"Libraries: {string.Join(", ", peff.Loader.ImportedLibraries.Select(l => l.Name))}");

            if(peff.Loader.ExportedSymbols.Count > 0)
                parts.Add($"Exported symbols: {string.Join(", ", peff.Loader.ExportedSymbols.Take(20).Select(s => s.Name))}");
        }

        if(peff.Overlays.Count > 0) parts.Add($"Overlays: {peff.Overlays.Count}");
        if(peff.Strings.Count  > 0) parts.Add($"Strings: {peff.Strings.Count}");
        parts.Add(peff.Information);

        return string.Join(", ", parts);
    }

    static async Task<byte[]?> LoadBeOsFallbackIconAsync(CancellationToken cancellationToken)
    {
        try
        {
            var                uri    = new Uri("avares://WhereDidItEnd/Assets/icons/be.png");
            await using Stream stream = AssetLoader.Open(uri);
            using var          ms     = new MemoryStream();
            await stream.CopyToAsync(ms, cancellationToken);

            return ms.ToArray();
        }
        catch
        {
            return null;
        }
    }
}