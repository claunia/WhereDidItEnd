using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WhereDidItEnd.Database;
using WhereDidItEnd.Database.Models;
using WhereDidItEnd.Helpers;
using WhereDidItEnd.Models;

namespace WhereDidItEnd.Services;

public sealed class SearchService
{
    public async Task<IReadOnlyList<SearchResultItem>> SearchAsync(WhereDidItEndContext context, string? searchText,
                                                                   IEnumerable<SearchCriterion> criteria,
                                                                   SearchBooleanCombiner combiner,
                                                                   CancellationToken cancellationToken = default)
    {
        string simpleText = Normalize(searchText);
        List<SearchCriterion> activeCriteria = criteria.Where(IsActiveCriterion)
                                                       .Select(c => c.Clone())
                                                       .ToList();

        if(simpleText.Length == 0 && activeCriteria.Count == 0) return [];

        HashSet<long> simpleContentMatches = simpleText.Length > 0
                                                 ? await QueryFullTextMatchesAsync(context, simpleText, cancellationToken)
                                                 : [];

        Dictionary<SearchCriterion, HashSet<long>> criterionContentMatches =
            await BuildCriterionContentMatchesAsync(context, activeCriteria, cancellationToken);

        List<SearchDocument> documents = await context.FileNodes.AsNoTracking()
                                                    .Select(fn => new SearchDocument
                                                     {
                                                         FileNodeId            = fn.Id,
                                                         FileId                = fn.FileId,
                                                         VolumeId              = fn.VolumeId,
                                                         VolumeName            = fn.Volume.Name,
                                                         VolumeType            = fn.Volume.Type.ToString(),
                                                         VolumeSerial          = fn.Volume.SerialNumber,
                                                         VolumeLocation        = fn.Volume.Location,
                                                         VolumeDescription     = fn.Volume.Description,
                                                         VolumeMountPoint      = fn.Volume.LastMountPoint,
                                                         VolumeScanned         = fn.Volume.LastScanned,
                                                         Filename              = fn.Filename,
                                                         Path                  = fn.Path,
                                                         Size                  = fn.Size,
                                                         LastAccessed          = fn.LastAccessed,
                                                         LastModified          = fn.LastModified,
                                                         Created               = fn.Created,
                                                         BackedUp              = fn.BackedUp,
                                                         LastChanged           = fn.LastChanged,
                                                         DateAdded             = fn.DateAdded,
                                                         Uid                   = fn.Uid,
                                                         Gid                   = fn.Gid,
                                                         Mode                  = fn.Mode,
                                                         Attributes            = fn.Attributes,
                                                         UnixAttributes        = fn.UnixAttributes,
                                                         Comments              = fn.Comments,
                                                         FileType              = fn.File.Type,
                                                         MimeType              = fn.File.MimeType,
                                                         Hash                  = fn.File.Hash,
                                                         VirusName             = fn.File.VirusName,
                                                         Information           = fn.File.Information,
                                                         FirstSeenAt           = fn.File.FirstSeenAt,
                                                         Exif                  = fn.File.EXIF,
                                                         SearchTextState       = fn.File.SearchTextState,
                                                         SearchTextCharacterCount =
                                                             fn.File.SearchText != null ? fn.File.SearchText.CharacterCount : 0,
                                                         Tags = fn.FileNodeTags.Select(fnt => fnt.Tag.Name).ToList()
                                                     })
                                                    .ToListAsync(cancellationToken);

        var results = new List<SearchResultItem>();

        foreach(SearchDocument document in documents)
        {
            var badges = new List<string>();

            if(simpleText.Length > 0)
            {
                List<string> simpleBadges = FindSimpleMatches(document, simpleText);

                if(simpleContentMatches.Contains(document.FileId))
                    simpleBadges.Add("Document Contents");

                if(simpleBadges.Count == 0) continue;
                badges.AddRange(simpleBadges);
            }

            if(activeCriteria.Count > 0)
            {
                List<CriterionMatch> criterionMatches =
                    activeCriteria.Select(c => MatchCriterion(document, c, criterionContentMatches)).ToList();

                bool matched = combiner == SearchBooleanCombiner.And
                                   ? criterionMatches.All(m => m.Matched)
                                   : criterionMatches.Any(m => m.Matched);

                if(!matched) continue;

                badges.AddRange(criterionMatches.Where(m => m.Matched).SelectMany(m => m.Badges));
            }

            results.Add(new SearchResultItem
            {
                FileNodeId  = document.FileNodeId,
                VolumeId    = document.VolumeId,
                Name        = document.Filename,
                FullPath    = BuildFullPath(document.VolumeName, document.Path),
                VolumeName  = document.VolumeName,
                FileType    = string.IsNullOrWhiteSpace(document.FileType) ? document.MimeType : document.FileType,
                SizeDisplay = FormatHelpers.FormatBytes(document.Size),
                MatchBadges = badges.Distinct(StringComparer.OrdinalIgnoreCase).Take(6).ToList()
            });
        }

        return results.OrderBy(r => r.VolumeName, StringComparer.OrdinalIgnoreCase)
                      .ThenBy(r => r.FullPath, StringComparer.OrdinalIgnoreCase)
                      .ToList();
    }

    public async Task<SearchSelectionDetails?> LoadDetailsAsync(WhereDidItEndContext context, long fileNodeId,
                                                                CancellationToken cancellationToken = default)
    {
        FileNode? fileNode = await context.FileNodes.AsNoTracking()
                                          .Include(fn => fn.Volume)
                                          .Include(fn => fn.File)
                                          .Include(fn => fn.FileNodeTags)
                                          .ThenInclude(fnt => fnt.Tag)
                                          .FirstOrDefaultAsync(fn => fn.Id == fileNodeId, cancellationToken);

        if(fileNode is null) return null;

        Volume? volume = await context.Volumes.AsNoTracking()
                                      .Include(v => v.FileNodes)
                                      .FirstOrDefaultAsync(v => v.Id == fileNode.VolumeId, cancellationToken);

        if(volume is null) return null;

        return new SearchSelectionDetails
        {
            VolumeProperties    = BuildVolumeDetails(volume),
            File                = MapToFileItem(fileNode),
            FileLocationDisplay = BuildFullPath(fileNode.Volume.Name, fileNode.Path)
        };
    }

    private static async Task<Dictionary<SearchCriterion, HashSet<long>>> BuildCriterionContentMatchesAsync(
        WhereDidItEndContext context, IEnumerable<SearchCriterion> criteria, CancellationToken cancellationToken)
    {
        var matches = new Dictionary<SearchCriterion, HashSet<long>>();

        foreach(SearchCriterion criterion in criteria)
        {
            if(criterion.Field != SearchableField.DocumentContents ||
               criterion.Operator != SearchOperator.Contains)
                continue;

            string needle = Normalize(criterion.Value);
            matches[criterion] = needle.Length == 0
                                     ? []
                                     : await QueryFullTextMatchesAsync(context, needle, cancellationToken);
        }

        return matches;
    }

    private static async Task<HashSet<long>> QueryFullTextMatchesAsync(WhereDidItEndContext context, string searchText,
                                                                       CancellationToken cancellationToken)
    {
        string ftsQuery = BuildFtsQuery(searchText);
        if(ftsQuery.Length == 0) return [];

        SqliteConnection connection = (SqliteConnection)context.Database.GetDbConnection();
        bool mustClose = connection.State != System.Data.ConnectionState.Open;

        if(mustClose) await connection.OpenAsync(cancellationToken);

        try
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = """
                                  SELECT rowid
                                  FROM "FileSearchTextsFts"
                                  WHERE "FileSearchTextsFts" MATCH $query
                                  """;
            command.Parameters.AddWithValue("$query", ftsQuery);

            using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            var matches = new HashSet<long>();

            while(await reader.ReadAsync(cancellationToken))
                matches.Add(reader.GetInt64(0));

            return matches;
        }
        finally
        {
            if(mustClose) await connection.CloseAsync();
        }
    }

    private static string BuildFtsQuery(string searchText)
    {
        string[] tokens = searchText.Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries |
                                                                       StringSplitOptions.TrimEntries);

        if(tokens.Length == 0) return string.Empty;

        return string.Join(" AND ", tokens.Select(token => $"\"{token.Replace("\"", "\"\"")}\""));
    }

    private static List<string> FindSimpleMatches(SearchDocument document, string searchText)
    {
        var badges = new List<string>();

        foreach(FieldValue value in GetFieldValues(document, SearchableField.All))
        {
            if(Contains(value.Text, searchText)) badges.Add(value.Label);
        }

        return badges;
    }

    private static CriterionMatch MatchCriterion(SearchDocument document, SearchCriterion criterion,
                                                 IReadOnlyDictionary<SearchCriterion, HashSet<long>> criterionContentMatches)
    {
        if(criterion.Field == SearchableField.DocumentContents)
            return MatchDocumentContentsCriterion(document, criterion, criterionContentMatches);

        List<FieldValue> values = GetFieldValues(document, criterion.Field);
        var              badges = new List<string>();

        foreach(FieldValue value in values)
        {
            if(Matches(value, criterion))
                badges.Add(value.Label);
        }

        return new CriterionMatch(badges.Count > 0, badges);
    }

    private static CriterionMatch MatchDocumentContentsCriterion(
        SearchDocument document, SearchCriterion criterion,
        IReadOnlyDictionary<SearchCriterion, HashSet<long>> criterionContentMatches)
    {
        bool matched = criterion.Operator switch
        {
            SearchOperator.Contains => criterionContentMatches.TryGetValue(criterion, out HashSet<long>? matches) &&
                                       matches.Contains(document.FileId),
            SearchOperator.Exists => document.SearchTextState == SearchTextState.Stored &&
                                     document.SearchTextCharacterCount > 0,
            SearchOperator.IsEmpty => document.SearchTextState != SearchTextState.Stored ||
                                      document.SearchTextCharacterCount == 0,
            _ => false
        };

        return new CriterionMatch(matched, matched ? ["Document Contents"] : []);
    }

    private static bool Matches(FieldValue value, SearchCriterion criterion)
    {
        string needle = Normalize(criterion.Value);
        string second = Normalize(criterion.SecondValue);

        return criterion.Operator switch
        {
            SearchOperator.Exists      => !string.IsNullOrWhiteSpace(value.Text),
            SearchOperator.IsEmpty     => string.IsNullOrWhiteSpace(value.Text),
            SearchOperator.Contains    => needle.Length > 0 && Contains(value.Text, needle),
            SearchOperator.Equals      => needle.Length > 0 && string.Equals(value.Text, needle, StringComparison.OrdinalIgnoreCase),
            SearchOperator.StartsWith  => needle.Length > 0 && value.Text.StartsWith(needle, StringComparison.OrdinalIgnoreCase),
            SearchOperator.EndsWith    => needle.Length > 0 && value.Text.EndsWith(needle, StringComparison.OrdinalIgnoreCase),
            SearchOperator.GreaterThan => MatchesGreaterThan(value, needle),
            SearchOperator.LessThan    => MatchesLessThan(value, needle),
            SearchOperator.Between     => MatchesBetween(value, needle, second),
            _                          => false
        };
    }

    private static bool MatchesGreaterThan(FieldValue value, string needle)
    {
        if(value.Numeric.HasValue && TryParseDecimal(needle, out decimal numeric)) return value.Numeric.Value > numeric;
        if(value.Date.HasValue && TryParseDate(needle, out DateTime date)) return value.Date.Value > date;

        return false;
    }

    private static bool MatchesLessThan(FieldValue value, string needle)
    {
        if(value.Numeric.HasValue && TryParseDecimal(needle, out decimal numeric)) return value.Numeric.Value < numeric;
        if(value.Date.HasValue && TryParseDate(needle, out DateTime date)) return value.Date.Value < date;

        return false;
    }

    private static bool MatchesBetween(FieldValue value, string first, string second)
    {
        if(value.Numeric.HasValue && TryParseDecimal(first, out decimal numericMin) &&
           TryParseDecimal(second, out decimal numericMax))
            return value.Numeric.Value >= Math.Min(numericMin, numericMax) &&
                   value.Numeric.Value <= Math.Max(numericMin, numericMax);

        if(value.Date.HasValue && TryParseDate(first, out DateTime start) && TryParseDate(second, out DateTime end))
        {
            DateTime dateMin = start <= end ? start : end;
            DateTime dateMax = start <= end ? end : start;

            return value.Date.Value >= dateMin && value.Date.Value <= dateMax;
        }

        return false;
    }

    private static List<FieldValue> GetFieldValues(SearchDocument document, SearchableField field)
    {
        var values = new List<FieldValue>();

        if(field is SearchableField.All or SearchableField.VolumeName)
            values.Add(TextValue("Volume Name", document.VolumeName));
        if(field is SearchableField.All or SearchableField.VolumeType)
            values.Add(TextValue("Volume Type", document.VolumeType));
        if(field is SearchableField.All or SearchableField.VolumeSerialNumber)
            values.Add(TextValue("Volume Serial", document.VolumeSerial));
        if(field is SearchableField.All or SearchableField.VolumeLocation)
            values.Add(TextValue("Volume Location", document.VolumeLocation));
        if(field is SearchableField.All or SearchableField.VolumeDescription)
            values.Add(TextValue("Volume Description", document.VolumeDescription));
        if(field is SearchableField.All or SearchableField.VolumeLastMountPoint)
            values.Add(TextValue("Volume Mount Point", document.VolumeMountPoint));

        if(field is SearchableField.All or SearchableField.FileName)
            values.Add(TextValue("File Name", document.Filename));
        if(field is SearchableField.All or SearchableField.FilePath)
            values.Add(TextValue("File Path", document.Path));
        if(field is SearchableField.All or SearchableField.FileComments)
            values.Add(TextValue("Comments", document.Comments));
        if(field is SearchableField.All or SearchableField.FileSize)
            values.Add(NumericValue("Size", document.Size.ToString(CultureInfo.InvariantCulture), document.Size));
        if(field is SearchableField.All or SearchableField.FileDates)
            AddDateValues(values, document);
        if(field is SearchableField.All or SearchableField.FilePermissions)
        {
            values.Add(TextValue("Permissions", document.Mode == UnixFileMode.None ? string.Empty : document.Mode.ToString()));
            values.Add(TextValue("Owner UID", document.Uid?.ToString(CultureInfo.InvariantCulture)));
            values.Add(TextValue("Group GID", document.Gid?.ToString(CultureInfo.InvariantCulture)));
        }

        if(field is SearchableField.All or SearchableField.FileAttributes)
        {
            values.Add(TextValue("Attributes", document.Attributes == 0 ? string.Empty : document.Attributes.ToString()));
            values.Add(NumericValue("Unix Attributes", document.UnixAttributes.ToString(CultureInfo.InvariantCulture),
                                    document.UnixAttributes));
        }

        if(field is SearchableField.All or SearchableField.FileType)
            values.Add(TextValue("File Type", document.FileType));
        if(field is SearchableField.All or SearchableField.MimeType)
            values.Add(TextValue("MIME Type", document.MimeType));
        if(field is SearchableField.All or SearchableField.Hash)
            values.Add(TextValue("Hash", document.Hash.Length == 0 ? string.Empty : Convert.ToHexString(document.Hash)));
        if(field is SearchableField.All or SearchableField.VirusName)
            values.Add(TextValue("Virus", document.VirusName));
        if(field is SearchableField.All or SearchableField.Information)
            values.Add(TextValue("Information", document.Information));
        if(field is SearchableField.All or SearchableField.Tags)
            values.Add(TextValue("Tags", string.Join(", ", document.Tags.OrderBy(t => t, StringComparer.OrdinalIgnoreCase))));

        AddExifValues(values, document.Exif, field);

        return values;
    }

    private static void AddDateValues(List<FieldValue> values, SearchDocument document)
    {
        values.Add(DateValue("Volume Scanned", document.VolumeScanned));
        values.Add(DateValue("Created", document.Created));
        values.Add(DateValue("Modified", document.LastModified));
        values.Add(DateValue("Last Accessed", document.LastAccessed));
        values.Add(DateValue("Last Changed", document.LastChanged));
        values.Add(DateValue("Backed Up", document.BackedUp));
        values.Add(DateValue("Added to Archive", document.DateAdded));
        values.Add(DateValue("First Seen", document.FirstSeenAt));
    }

    private static void AddExifValues(List<FieldValue> values, EXIF? exif, SearchableField field)
    {
        if(exif is null) return;

        if(field is SearchableField.All or SearchableField.ExifAll)
        {
            foreach(PropertyInfo prop in typeof(EXIF).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                object? raw = prop.GetValue(exif);
                if(raw is null) continue;

                string text = FormatValue(raw);
                if(string.IsNullOrWhiteSpace(text)) continue;

                values.Add(new FieldValue(GetExifLabel(prop), text, TryGetNumeric(raw), raw as DateTime?));
            }

            return;
        }

        AddSpecificExifValue(values, exif, field);
    }

    private static void AddSpecificExifValue(List<FieldValue> values, EXIF exif, SearchableField field)
    {
        object? raw = field switch
        {
            SearchableField.ExifAuthor             => exif.Author,
            SearchableField.ExifCameraManufacturer => exif.CameraManufacturer,
            SearchableField.ExifCameraModel        => exif.CameraModel,
            SearchableField.ExifCreationDate       => exif.CreationDate,
            SearchableField.ExifIsoRating          => exif.IsoRating,
            SearchableField.ExifAperture           => exif.Aperture,
            SearchableField.ExifExposureTime       => exif.ExposureTime,
            SearchableField.ExifFocalLength        => exif.FocalLength,
            SearchableField.ExifSoftware           => exif.SoftwareUsed,
            _                                      => null
        };

        if(raw is null) return;

        string label = field.ToString().Replace("Exif", "EXIF ", StringComparison.Ordinal);
        values.Add(new FieldValue(label, FormatValue(raw), TryGetNumeric(raw), raw as DateTime?));
    }

    private static bool IsActiveCriterion(SearchCriterion criterion)
    {
        if(criterion.Operator is SearchOperator.Exists or SearchOperator.IsEmpty) return true;

        return !string.IsNullOrWhiteSpace(criterion.Value);
    }

    private static FileItem MapToFileItem(FileNode fn) => new()
    {
        Name           = fn.Filename,
        Path           = fn.Path,
        IsDirectory    = false,
        Size           = fn.Size,
        Modified       = fn.LastModified,
        FileType       = fn.File.Type,
        MimeType       = fn.File.MimeType,
        Information    = fn.File.Information ?? string.Empty,
        IconBytes      = fn.File.Icon,
        ThumbnailBytes = fn.File.Thumbnail,
        IconKind       = FileIconHelper.GetIconKind(fn.Filename, false, fn.File.MimeType),
        Properties     = FilePropertyBuilder.Build(fn)
    };

    private static List<FilePropertyRow> BuildVolumeDetails(Volume volume)
    {
        List<FilePropertyRow> rows = VolumePropertyBuilder.Build(volume);

        if(!string.IsNullOrWhiteSpace(volume.Description))
            rows.Add(new FilePropertyRow("Description", volume.Description));

        return rows;
    }

    private static string BuildFullPath(string volumeName, string path) =>
        string.IsNullOrWhiteSpace(path) ? volumeName : $"{volumeName}/{path}";

    private static FieldValue TextValue(string label, string? text) => new(label, text ?? string.Empty, null, null);

    private static FieldValue NumericValue(string label, string? text, ulong numeric) =>
        new(label, text ?? string.Empty, numeric, null);

    private static FieldValue DateValue(string label, DateTime? date) =>
        new(label, date.HasValue ? FormatDate(date.Value) : string.Empty, null, date);

    private static string Normalize(string? value) => value?.Trim() ?? string.Empty;

    private static bool Contains(string haystack, string needle) =>
        haystack.Contains(needle, StringComparison.OrdinalIgnoreCase);

    private static string FormatDate(DateTime dt) => dt.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    private static string FormatValue(object value) => value switch
    {
        DateTime dt => FormatDate(dt),
        Enum e      => FormatEnumValue(e),
        _           => value.ToString() ?? string.Empty
    };

    private static string FormatEnumValue(Enum value)
    {
        FieldInfo? field = value.GetType().GetField(value.ToString());
        DisplayAttribute? displayAttr = field?.GetCustomAttribute<DisplayAttribute>();

        return displayAttr?.GetName() ?? value.ToString();
    }

    private static string GetExifLabel(PropertyInfo prop)
    {
        DisplayNameAttribute? displayNameAttr = prop.GetCustomAttribute<DisplayNameAttribute>();
        return displayNameAttr?.DisplayName ?? prop.Name;
    }

    private static decimal? TryGetNumeric(object value) => value switch
    {
        byte b    => b,
        sbyte sb  => sb,
        short s   => s,
        ushort us => us,
        int i     => i,
        uint ui   => ui,
        long l    => l,
        ulong ul  => ul,
        float f   => (decimal)f,
        double d  => (decimal)d,
        decimal m => m,
        _         => null
    };

    private static bool TryParseDecimal(string value, out decimal numeric) =>
        decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out numeric);

    private static bool TryParseDate(string value, out DateTime date)
    {
        if(DateTime.TryParse(value, CultureInfo.CurrentCulture, DateTimeStyles.AssumeLocal, out date)) return true;

        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out date);
    }

    private sealed class SearchDocument
    {
        public long FileNodeId { get; init; }
        public long FileId { get; init; }
        public int VolumeId { get; init; }
        public string VolumeName { get; init; } = string.Empty;
        public string VolumeType { get; init; } = string.Empty;
        public string? VolumeSerial { get; init; }
        public string? VolumeLocation { get; init; }
        public string? VolumeDescription { get; init; }
        public string VolumeMountPoint { get; init; } = string.Empty;
        public DateTime VolumeScanned { get; init; }
        public string Filename { get; init; } = string.Empty;
        public string Path { get; init; } = string.Empty;
        public ulong Size { get; init; }
        public DateTime? LastAccessed { get; init; }
        public DateTime? LastModified { get; init; }
        public DateTime? Created { get; init; }
        public DateTime? BackedUp { get; init; }
        public DateTime? LastChanged { get; init; }
        public DateTime DateAdded { get; init; }
        public uint? Gid { get; init; }
        public uint? Uid { get; init; }
        public UnixFileMode Mode { get; init; }
        public FileAttributes Attributes { get; init; }
        public ulong UnixAttributes { get; init; }
        public string? Comments { get; init; }
        public string FileType { get; init; } = string.Empty;
        public string MimeType { get; init; } = string.Empty;
        public byte[] Hash { get; init; } = [];
        public string? VirusName { get; init; }
        public string? Information { get; init; }
        public DateTime FirstSeenAt { get; init; }
        public EXIF? Exif { get; init; }
        public SearchTextState SearchTextState { get; init; }
        public int SearchTextCharacterCount { get; init; }
        public List<string> Tags { get; init; } = [];
    }

    private sealed record FieldValue(string Label, string Text, decimal? Numeric, DateTime? Date);

    private sealed record CriterionMatch(bool Matched, IReadOnlyList<string> Badges);
}
