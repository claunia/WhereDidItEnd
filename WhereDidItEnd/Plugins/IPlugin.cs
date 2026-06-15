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

public interface IPlugin
{
    string Name { get; }

    Guid UniqueId { get; }

    Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken);
}