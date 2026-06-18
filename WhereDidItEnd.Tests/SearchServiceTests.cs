using Microsoft.EntityFrameworkCore;
using WhereDidItEnd.Database;
using WhereDidItEnd.Database.Models;
using WhereDidItEnd.Models;
using WhereDidItEnd.Services;
using Xunit;
using DbFile = WhereDidItEnd.Database.Models.File;
using File = System.IO.File;

namespace WhereDidItEnd.Tests;

public sealed class SearchServiceTests
{
    [Fact]
    public async Task SimpleSearch_MatchesFilenameAndPath()
    {
        await using SearchFixture fixture = await SearchFixture.CreateAsync();
        var service = new SearchService();

        IReadOnlyList<SearchResultItem> results =
            await service.SearchAsync(fixture.Context, "manual", [], SearchBooleanCombiner.And);

        SearchResultItem result = Assert.Single(results);
        Assert.Equal("System Backup/docs/manual.txt", result.FullPath);
        Assert.Contains(result.MatchBadges, badge => badge == "File Name" || badge == "File Path");
    }

    [Fact]
    public async Task SimpleSearch_MatchesVolumePropertyAndReturnsFilesOnVolume()
    {
        await using SearchFixture fixture = await SearchFixture.CreateAsync();
        var service = new SearchService();

        IReadOnlyList<SearchResultItem> results =
            await service.SearchAsync(fixture.Context, "archive shelf", [], SearchBooleanCombiner.And);

        Assert.Equal(2, results.Count);
        Assert.All(results, result => Assert.Equal("System Backup", result.VolumeName));
    }

    [Fact]
    public async Task SimpleSearch_MatchesFileInformation()
    {
        await using SearchFixture fixture = await SearchFixture.CreateAsync();
        var service = new SearchService();

        IReadOnlyList<SearchResultItem> results =
            await service.SearchAsync(fixture.Context, "powerpc executable", [], SearchBooleanCombiner.And);

        SearchResultItem result = Assert.Single(results);
        Assert.Equal("System Backup/bin/tool", result.FullPath);
        Assert.Contains("Information", result.MatchBadges);
    }

    [Fact]
    public async Task SimpleSearch_MatchesDocumentContents()
    {
        await using SearchFixture fixture = await SearchFixture.CreateAsync();
        var service = new SearchService();

        IReadOnlyList<SearchResultItem> results =
            await service.SearchAsync(fixture.Context, "troubleshooting", [], SearchBooleanCombiner.And);

        SearchResultItem result = Assert.Single(results);
        Assert.Equal("System Backup/docs/manual.txt", result.FullPath);
        Assert.Contains("Document Contents", result.MatchBadges);
    }

    [Fact]
    public async Task SimpleSearch_MatchesExifValues()
    {
        await using SearchFixture fixture = await SearchFixture.CreateAsync();
        var service = new SearchService();

        IReadOnlyList<SearchResultItem> results =
            await service.SearchAsync(fixture.Context, "nikon", [], SearchBooleanCombiner.And);

        SearchResultItem result = Assert.Single(results);
        Assert.Equal("Photo Card/DCIM/photo.jpg", result.FullPath);
        Assert.Contains("Camera manufacturer", result.MatchBadges);
    }

    [Fact]
    public async Task SimpleSearch_MatchesTags()
    {
        await using SearchFixture fixture = await SearchFixture.CreateAsync();
        var service = new SearchService();

        IReadOnlyList<SearchResultItem> results =
            await service.SearchAsync(fixture.Context, "favorite", [], SearchBooleanCombiner.And);

        SearchResultItem result = Assert.Single(results);
        Assert.Equal("Photo Card/DCIM/photo.jpg", result.FullPath);
        Assert.Contains("Tags", result.MatchBadges);
    }

    [Fact]
    public async Task AdvancedSearch_CombinesCriteriaWithAnd()
    {
        await using SearchFixture fixture = await SearchFixture.CreateAsync();
        var service = new SearchService();
        SearchCriterion[] criteria =
        [
            new() { Field = SearchableField.VolumeName, Operator = SearchOperator.Contains, Value = "System" },
            new() { Field = SearchableField.FileType, Operator = SearchOperator.Contains, Value = "Executable" }
        ];

        IReadOnlyList<SearchResultItem> results =
            await service.SearchAsync(fixture.Context, "", criteria, SearchBooleanCombiner.And);

        SearchResultItem result = Assert.Single(results);
        Assert.Equal("System Backup/bin/tool", result.FullPath);
    }

    [Fact]
    public async Task AdvancedSearch_CombinesCriteriaWithOr()
    {
        await using SearchFixture fixture = await SearchFixture.CreateAsync();
        var service = new SearchService();
        SearchCriterion[] criteria =
        [
            new() { Field = SearchableField.MimeType, Operator = SearchOperator.Contains, Value = "jpeg" },
            new() { Field = SearchableField.FileComments, Operator = SearchOperator.Contains, Value = "release" }
        ];

        IReadOnlyList<SearchResultItem> results =
            await service.SearchAsync(fixture.Context, "", criteria, SearchBooleanCombiner.Or);

        Assert.Equal(2, results.Count);
        Assert.Contains(results, result => result.FullPath == "Photo Card/DCIM/photo.jpg");
        Assert.Contains(results, result => result.FullPath == "System Backup/bin/tool");
    }

    [Fact]
    public async Task AdvancedSearch_AppliesNumericAndDateOperators()
    {
        await using SearchFixture fixture = await SearchFixture.CreateAsync();
        var service = new SearchService();
        SearchCriterion[] criteria =
        [
            new() { Field = SearchableField.FileSize, Operator = SearchOperator.GreaterThan, Value = "1000" },
            new()
            {
                Field       = SearchableField.FileDates,
                Operator    = SearchOperator.Between,
                Value       = "2026-06-01",
                SecondValue = "2026-06-30"
            }
        ];

        IReadOnlyList<SearchResultItem> results =
            await service.SearchAsync(fixture.Context, "", criteria, SearchBooleanCombiner.And);

        SearchResultItem result = Assert.Single(results);
        Assert.Equal("Photo Card/DCIM/photo.jpg", result.FullPath);
    }

    [Fact]
    public async Task AdvancedSearch_DocumentContentsContains_UsesStoredSearchText()
    {
        await using SearchFixture fixture = await SearchFixture.CreateAsync();
        var service = new SearchService();
        SearchCriterion[] criteria =
        [
            new() { Field = SearchableField.DocumentContents, Operator = SearchOperator.Contains, Value = "quickstart" }
        ];

        IReadOnlyList<SearchResultItem> results =
            await service.SearchAsync(fixture.Context, "", criteria, SearchBooleanCombiner.And);

        SearchResultItem result = Assert.Single(results);
        Assert.Equal("System Backup/docs/manual.txt", result.FullPath);
        Assert.Contains("Document Contents", result.MatchBadges);
    }

    [Fact]
    public async Task AdvancedSearch_DocumentContentsExistsAndIsEmpty_RespectStoredState()
    {
        await using SearchFixture fixture = await SearchFixture.CreateAsync();
        var service = new SearchService();

        IReadOnlyList<SearchResultItem> existsResults =
            await service.SearchAsync(fixture.Context,
                                      "",
                                      [new SearchCriterion
                                      {
                                          Field = SearchableField.DocumentContents, Operator = SearchOperator.Exists
                                      }],
                                      SearchBooleanCombiner.And);

        Assert.Single(existsResults);
        Assert.Equal("System Backup/docs/manual.txt", existsResults[0].FullPath);

        IReadOnlyList<SearchResultItem> emptyResults =
            await service.SearchAsync(fixture.Context,
                                      "",
                                      [new SearchCriterion
                                      {
                                          Field = SearchableField.DocumentContents, Operator = SearchOperator.IsEmpty
                                      }],
                                      SearchBooleanCombiner.And);

        Assert.Equal(2, emptyResults.Count);
        Assert.Contains(emptyResults, result => result.FullPath == "System Backup/bin/tool");
        Assert.Contains(emptyResults, result => result.FullPath == "Photo Card/DCIM/photo.jpg");
    }

    [Fact]
    public async Task LoadDetailsAsync_LoadsVolumeAndFileDetailsWithoutNoTrackingCycles()
    {
        await using SearchFixture fixture = await SearchFixture.CreateAsync();
        var service = new SearchService();
        IReadOnlyList<SearchResultItem> results =
            await service.SearchAsync(fixture.Context, "manual", [], SearchBooleanCombiner.And);

        SearchResultItem result = Assert.Single(results);
        SearchSelectionDetails? details = await service.LoadDetailsAsync(fixture.Context, result.FileNodeId);

        Assert.NotNull(details);
        Assert.Equal("manual.txt", details.File.Name);
        Assert.Equal("System Backup/docs/manual.txt", details.FileLocationDisplay);
        Assert.Contains(details.VolumeProperties, row => row.Label == "File Count" && row.Value == "2");
        Assert.Contains(details.File.Properties, row => row.Label == "Size");
    }

    private sealed class SearchFixture : IAsyncDisposable
    {
        private readonly string path;

        private SearchFixture(string path, WhereDidItEndContext context)
        {
            this.path = path;
            Context   = context;
        }

        public WhereDidItEndContext Context { get; }

        public static async Task<SearchFixture> CreateAsync()
        {
            string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");

            DbContextOptions<WhereDidItEndContext> options =
                new DbContextOptionsBuilder<WhereDidItEndContext>().UseSqlite($"Data Source={path}").Options;

            var context = new WhereDidItEndContext(options);
            await context.Database.MigrateAsync();
            await SeedAsync(context);

            return new SearchFixture(path, context);
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();

            if(File.Exists(path)) File.Delete(path);
        }

        private static async Task SeedAsync(WhereDidItEndContext context)
        {
            var backup = new Volume
            {
                Name           = "System Backup",
                LastMountPoint = "/mnt/backup",
                LastScanned    = new DateTime(2026, 6, 17, 10, 0, 0, DateTimeKind.Utc),
                Type           = VolumeType.SSD,
                Description    = "Archive shelf copy",
                Location       = "Archive Shelf"
            };

            var photoCard = new Volume
            {
                Name           = "Photo Card",
                LastMountPoint = "/media/photo",
                LastScanned    = new DateTime(2026, 6, 16, 10, 0, 0, DateTimeKind.Utc),
                Type           = VolumeType.FlashDrive,
                Description    = "Camera import",
                Location       = "Desk"
            };

            var manualFile = new DbFile
            {
                Hash            = [1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1],
                Size            = 800,
                Type            = "Text document",
                MimeType        = "text/plain",
                SearchTextState = SearchTextState.Stored,
                SearchText      = new FileSearchText
                {
                    Text              = "Quickstart troubleshooting guide for the archive manual",
                    CharacterCount    = 53,
                    ExtractedAtUtc    = new DateTime(2026, 6, 17, 11, 0, 0, DateTimeKind.Utc),
                    ExtractorPluginId = Guid.NewGuid().ToString(),
                    WasTruncated      = false
                }
            };

            var executableFile = new DbFile
            {
                Hash            = [2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2],
                Size            = 950,
                Type            = "Executable",
                MimeType        = "application/octet-stream",
                Information     = "PowerPC executable with release metadata",
                SearchTextState = SearchTextState.SkippedBySetting
            };

            var photoFile = new DbFile
            {
                Hash            = [3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3],
                Size            = 2048,
                Type            = "JPEG image",
                MimeType        = "image/jpeg",
                Information     = "Landscape photo",
                EXIF            = CreateExif(),
                SearchTextState = SearchTextState.NotSupported
            };

            var favorite = new Tag { Name = "favorite" };
            var release = new Tag { Name = "release" };

            var manual = new FileNode
            {
                Volume       = backup,
                File         = manualFile,
                Filename     = "manual.txt",
                Path         = "docs/manual.txt",
                Size         = 800,
                LastModified = new DateTime(2026, 5, 1, 12, 0, 0, DateTimeKind.Utc)
            };

            var tool = new FileNode
            {
                Volume       = backup,
                File         = executableFile,
                Filename     = "tool",
                Path         = "bin/tool",
                Size         = 950,
                Comments     = "release binary",
                LastModified = new DateTime(2026, 5, 2, 12, 0, 0, DateTimeKind.Utc)
            };

            var photo = new FileNode
            {
                Volume       = photoCard,
                File         = photoFile,
                Filename     = "photo.jpg",
                Path         = "DCIM/photo.jpg",
                Size         = 2048,
                Created      = new DateTime(2026, 6, 10, 12, 0, 0, DateTimeKind.Utc),
                LastModified = new DateTime(2026, 6, 10, 12, 0, 0, DateTimeKind.Utc)
            };

            photo.FileNodeTags.Add(new FileNodeTag { FileNode = photo, Tag = favorite });
            tool.FileNodeTags.Add(new FileNodeTag { FileNode = tool, Tag = release });

            context.AddRange(backup, photoCard, manualFile, executableFile, photoFile, favorite, release, manual, tool, photo);
            await context.SaveChangesAsync();
        }

        private static EXIF CreateExif() => new()
        {
            Aperture             = 2.8,
            Author               = string.Empty,
            CameraManufacturer   = "Nikon",
            CameraModel          = "D700",
            Comments             = string.Empty,
            CreationDate         = new DateTime(2026, 6, 10, 11, 30, 0, DateTimeKind.Utc),
            DigitalZoomRatio     = null,
            ExifVersion          = "2.3",
            ExposureTime         = 0.01,
            Focal                = null,
            FocalLength          = 50,
            FocalLengthEquivalent = null,
            HorizontalResolution = null,
            IsoRating            = 400,
            Lens                 = string.Empty,
            SoftwareUsed         = "Camera Capture",
            VerticalResolution   = null
        };
    }
}
