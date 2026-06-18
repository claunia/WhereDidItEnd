using Microsoft.EntityFrameworkCore;
using WhereDidItEnd.Database.Models;
using File = WhereDidItEnd.Database.Models.File;

namespace WhereDidItEnd.Database;

public class WhereDidItEndContext : DbContext
{
    public WhereDidItEndContext() {}

    public WhereDidItEndContext(DbContextOptions<WhereDidItEndContext> options) : base(options) {}
    public DbSet<Volume>       Volumes       { get; set; }
    public DbSet<FileNode>     FileNodes     { get; set; }
    public DbSet<FolderIcon>   FolderIcons   { get; set; }
    public DbSet<File>         Files         { get; set; }
    public DbSet<FileSearchText> FileSearchTexts { get; set; }
    public DbSet<Tag>          Tags          { get; set; }
    public DbSet<FileNodeTag>  FileNodeTags  { get; set; }
    public DbSet<DocumentInfo> DocumentInfos { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if(!optionsBuilder.IsConfigured) optionsBuilder.UseSqlite("Data Source=WhereDidItEnd.db");
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DocumentInfo>()
                    .HasData(new DocumentInfo
                     {
                         Id            = 1,
                         ApplicationId = "WhereDidItEnd",
                         CreatedAt     = new DateTime(2026, 6, 6, 0, 0, 0, DateTimeKind.Utc)
                     });

        modelBuilder.Entity<File>().OwnsOne(f => f.EXIF, builder => { builder.ToJson(); });

        modelBuilder.Entity<File>()
                    .HasOne(f => f.SearchText)
                    .WithOne(st => st.File)
                    .HasForeignKey<FileSearchText>(st => st.FileId)
                    .OnDelete(DeleteBehavior.Cascade);

        // Volume → FileNode: cascade delete (unmounting volume deletes all file entries)
        modelBuilder.Entity<FileNode>()
                    .HasOne(fn => fn.Volume)
                    .WithMany(v => v.FileNodes)
                    .HasForeignKey(fn => fn.VolumeId)
                    .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<FolderIcon>()
                    .HasOne(fi => fi.Volume)
                    .WithMany(v => v.FolderIcons)
                    .HasForeignKey(fi => fi.VolumeId)
                    .OnDelete(DeleteBehavior.Cascade);

        // File → FileNode: cascade delete (deleting file content removes all instances)
        modelBuilder.Entity<FileNode>()
                    .HasOne(fn => fn.File)
                    .WithMany(f => f.FileNodes)
                    .HasForeignKey(fn => fn.FileId)
                    .OnDelete(DeleteBehavior.Cascade);

        // FileNode ↔ Tag: many-to-many via FileNodeTag junction table
        modelBuilder.Entity<FileNodeTag>()
                    .HasKey(fnt => new
                     {
                         fnt.FileNodeId,
                         fnt.TagId
                     });

        modelBuilder.Entity<FileNodeTag>()
                    .HasOne(fnt => fnt.FileNode)
                    .WithMany(fn => fn.FileNodeTags)
                    .HasForeignKey(fnt => fnt.FileNodeId)
                    .OnDelete(DeleteBehavior.Cascade);

        // Tag → FileNodeTag: restrict delete (user deletes tag; file references remain but lose tag)
        modelBuilder.Entity<FileNodeTag>()
                    .HasOne(fnt => fnt.Tag)
                    .WithMany(t => t.FileNodeTags)
                    .HasForeignKey(fnt => fnt.TagId)
                    .OnDelete(DeleteBehavior.Restrict);

        // Unique constraint on Tag.Name (case-insensitive)
        modelBuilder.Entity<Tag>().HasIndex(t => t.Name).IsUnique();

        // Indexes for optimal query performance
        modelBuilder.Entity<FileNode>().HasIndex(fn => fn.VolumeId);
        modelBuilder.Entity<FileNode>().HasIndex(fn => fn.FileId);
        modelBuilder.Entity<FileNode>().HasIndex(fn => fn.Filename);
        modelBuilder.Entity<FileNode>().HasIndex(fn => fn.Path);

        modelBuilder.Entity<FileNode>()
                    .HasIndex(fn => new
                     {
                         fn.VolumeId,
                         fn.FileId
                     });

        modelBuilder.Entity<FileNode>().HasIndex(fn => fn.Comments);

        modelBuilder.Entity<FolderIcon>().HasIndex(fi => new
         {
             fi.VolumeId,
             fi.RelativePath
         }).IsUnique();

        modelBuilder.Entity<File>().HasIndex(f => f.Hash);
        modelBuilder.Entity<File>().HasIndex(f => f.Size);
        modelBuilder.Entity<File>().HasIndex(f => f.SearchTextState);

        modelBuilder.Entity<FileNodeTag>().HasIndex(fnt => fnt.FileNodeId);
        modelBuilder.Entity<FileNodeTag>().HasIndex(fnt => fnt.TagId);

        modelBuilder.Entity<Volume>().HasIndex(v => v.SerialNumber);
        modelBuilder.Entity<Volume>().HasIndex(v => v.Description);
    }
}
