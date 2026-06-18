# Where Did It End?

`Where Did It End?` is a desktop file cataloguing application for people with archives spread across many places: external drives, USB sticks, NAS shares, old optical media, backup folders, and whatever else has accumulated over the years.

Its goal is simple: help you answer "where did that file end up?" without needing every disk, folder, or network location mounted at the same time.

## What it does

Where Did It End scans a folder or mounted volume and stores a searchable record of what it found in a local document database.

That record can include:

- File and folder names
- Full paths
- File sizes and timestamps
- Volume details such as name, location, type, mount point, and serial number when available
- Detected file type and MIME information
- Format-specific metadata extracted by plugins
- Full text extracted from some document formats, if you choose to store document contents during import
- Thumbnails, icons, and media previews for supported formats

In practice, that means you can build a catalog of offline or infrequently connected storage and still search it later from one place.

## Why this exists

Years ago, disk cataloguers were common because removable media was everywhere. You would scan a floppy disk or CD, save its contents to a catalog, and later search the catalog instead of digging through a pile of labeled media.

That problem never really disappeared. The media changed, but the question stayed the same.

Today the "pile of disks" may be:

- A stack of external hard drives
- A drawer full of USB sticks and SD cards
- Old CD-Rs or DVDs
- Several NAS shares
- Archived project folders copied between machines

Modern storage holds far more data than old removable media ever did, which makes remembering where something was saved even harder. Where Did It End is my take on that old category of software, updated for current file types and storage habits.

## How it works

The application uses a local SQLite-based document format (`.wde`) to store your catalog.

Typical workflow:

1. Create or open a catalog document.
2. Import a folder or mounted volume.
3. Let the scanner record the directory structure and analyze the files it finds.
4. Search later by filename, path, metadata, volume, or extracted document text.

If you rescan the same volume, the app can detect an existing entry and let you update it instead of creating a duplicate.

## What makes it more than a file list

Where Did It End is plugin-driven. It does not just record filenames: it tries to understand what each file is and extract useful information from it.

Current capabilities include:

- Generic file identification using a magic database in the style of `file(1)`
- Image recognition and thumbnail extraction through ImageMagick-supported formats
- Audio and video analysis through FFmpeg/ffprobe, including previews where supported
- Document metadata extraction and text extraction for several document families
- Specialized executable-format analysis for multiple historical and modern platforms

## Document and media support

The exact set of supported formats will continue to evolve, but current highlights include:

- PDF documents
- Office Open XML documents such as `.docx`, `.xlsx`, and `.pptx`
- OpenDocument formats used by LibreOffice and OpenOffice
- OLE-based legacy document formats, including older Microsoft Word-era files
- Plain text and Windows Write documents
- Images supported by ImageMagick
- Audio and video formats supported by FFmpeg

For searchable document contents, you can choose during import whether to store extracted text. That makes searching much more powerful, but it also makes imports slower and the resulting catalog database larger.

## Executable-format metadata

One area the project pays unusual attention to is executable formats. In addition to generic file identification, the app includes format-aware analysis for several executable families, including formats from DOS, Windows, OS/2, ELF-based systems, classic Mac-related formats, Amiga, Atari ST, GEOS, GEM, BeOS, and others.

That part of the project is especially useful if your archive includes old software collections, abandonware dumps, retro development kits, or historically interesting binaries that deserve better labeling than "unknown executable".

## Search

Search is meant to be useful for real archives, not just toy examples.

You can search across:

- Simple text matches
- File metadata
- Volume metadata
- Detected file type information
- Stored document contents

The UI also supports more advanced criteria so you can narrow results down instead of relying on one big text box.

## Tech notes

- Built with .NET and Avalonia
- Uses SQLite for the catalog document
- Uses plugin-based analysis for file-specific metadata
- Can provision FFmpeg binaries for media analysis

## Maintenance status

This project is not under active, scheduled maintenance.

It was created as a side project because I wanted this kind of tool, wanted to experiment with ideas around file analysis, and had some time to build it. I still may return to it when interest and time line up, but I am not treating it as a regularly maintained product.

What that means in practice:

- Bug reports are welcome, but responses may be slow
- Feature requests may not be implemented
- Pull requests are appreciated, especially focused ones
- Releases and fixes will likely happen irregularly rather than on a roadmap

So the honest version is: this project is not abandoned, but it is also not something I am actively maintaining week to week.

## Building

```bash
dotnet restore WhereDidItEnd.slnx
dotnet build WhereDidItEnd.slnx -c Debug
dotnet test WhereDidItEnd.Tests/WhereDidItEnd.Tests.csproj -c Debug
```

## Contributing

Contributions are welcome. Small, focused pull requests are the easiest to review and merge.

If you are working on parser or plugin support for a new file format, real sample files and source-backed format references are far more useful than extension-based guesses.
