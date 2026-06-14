namespace WhereDidItEnd.Plugins.Magic;

public sealed record MagicMatchResult
    (bool Matched, string Description, string? MimeType, IReadOnlyList<string>? Extensions, int Strength)
{
    public static readonly MagicMatchResult NoMatch = new(false, "data", null, null, 0);
}