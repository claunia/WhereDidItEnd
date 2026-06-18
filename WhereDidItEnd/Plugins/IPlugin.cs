using WhereDidItEnd.Database.Models;

namespace WhereDidItEnd.Plugins;

public record PluginAnalysisResult
(
    bool    Identified,
    byte[]? Thumbnail,
    byte[]? Icon,
    string? Information,
    string? Type,
    string? MimeType,
    EXIF?   Exif = null
);

public record SearchTextExtractionResult
(
    bool   Identified,
    string Text,
    bool   WasTruncated,
    Guid   ExtractorPluginId
);

public interface IPlugin
{
    string Name { get; }

    Guid UniqueId { get; }

    Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken);
}

public interface ISearchTextPlugin
{
    Task<SearchTextExtractionResult?> ExtractSearchTextAsync(string filePath, CancellationToken cancellationToken);
}
