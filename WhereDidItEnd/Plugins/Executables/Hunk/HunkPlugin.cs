namespace WhereDidItEnd.Plugins.Executables.Hunk;

public sealed class HunkPlugin : IPlugin
{
    public string Name => "AmigaDOS Hunk Plugin";

    public Guid UniqueId => new("550e8400-e29b-41d4-a716-446655440024");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            var magic = new byte[4];

            await using(FileStream fs = File.OpenRead(filePath))
            {
                if(await fs.ReadAsync(magic, cancellationToken) != magic.Length) return null;
            }

            if(magic[0] != 0x00 || magic[1] != 0x00 || magic[2] != 0x03 || magic[3] != 0xF3) return null;

            Hunk? hunk = await Task.Run(() =>
                                        {
                                            try
                                            {
                                                return new Hunk(filePath);
                                            }
                                            catch
                                            {
                                                return null;
                                            }
                                        },
                                        cancellationToken);

            if(hunk is not { Recognized: true }) return null;

            return new PluginAnalysisResult(true,
                                            null,
                                            null,
                                            BuildInformation(hunk),
                                            BuildType(hunk),
                                            "application/x-amiga-hunk-executable");
        }
        catch
        {
            return null;
        }
    }

    static string BuildType(Hunk hunk) => hunk.Architectures.Count > 0
                                              ? $"AmigaDOS loadseg executable, {string.Join(", ", hunk.Architectures)}"
                                              : "AmigaDOS loadseg executable";

    static string BuildInformation(Hunk hunk)
    {
        var parts = new List<string>();

        if(hunk.Architectures.Count > 0) parts.Add($"Architecture: {string.Join(", ", hunk.Architectures)}");
        if(hunk.Header              != null) parts.Add($"Hunks: {hunk.Header.FirstHunk}..{hunk.Header.LastHunk}");
        parts.Add($"Segments: {hunk.Segments.Count}");
        parts.Add($"Relocations: {hunk.Relocations.Sum(r => r.Groups.Sum(g => g.Offsets.Count))}");
        if(hunk.Symbols.Count     > 0) parts.Add($"Symbols: {hunk.Symbols.Count}");
        if(hunk.DebugBlocks.Count > 0) parts.Add($"Debug blocks: {hunk.DebugBlocks.Count}");
        if(hunk.Overlays.Count    > 0) parts.Add($"Overlays: {hunk.Overlays.Count}");
        if(hunk.Strings.Count     > 0) parts.Add($"Strings: {hunk.Strings.Count}");
        parts.Add(hunk.Information);

        return string.Join(", ", parts);
    }
}