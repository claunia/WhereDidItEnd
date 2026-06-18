using WhereDidItEnd.Models;

namespace WhereDidItEnd.Helpers;

public static class FileIconHelper
{
    public static FileIconKind GetIconKind(string filename, bool isDirectory, string? mimeType = null)
    {
        if(isDirectory) return FileIconKind.Folder;

        if(!string.IsNullOrEmpty(mimeType))
        {
            return mimeType.ToLowerInvariant() switch
                   {
                       var m when m.StartsWith("image/") => FileIconKind.Image,
                       var m when m.StartsWith("video/") => FileIconKind.Video,
                       var m when m.StartsWith("audio/") => FileIconKind.Audio,
                       "application/pdf"                 => FileIconKind.Pdf,
                       var m when m.StartsWith("application/vnd.openxmlformats-officedocument.wordprocessingml") =>
                           FileIconKind.Document,
                       var m when m.StartsWith("application/vnd.ms-word") => FileIconKind.Document,
                       var m when m.StartsWith("application/msword")      => FileIconKind.Document,
                       "application/vnd.oasis.opendocument.text"          => FileIconKind.Document,
                       var m when m.StartsWith("application/vnd.openxmlformats-officedocument.spreadsheetml") =>
                           FileIconKind.Spreadsheet,
                       var m when m.StartsWith("application/vnd.ms-excel") => FileIconKind.Spreadsheet,
                       "application/vnd.oasis.opendocument.spreadsheet"    => FileIconKind.Spreadsheet,
                       var m when m.StartsWith("application/vnd.openxmlformats-officedocument.presentationml") =>
                           FileIconKind.Document,
                       "application/vnd.oasis.opendocument.presentation" => FileIconKind.Document,
                       var m when m.StartsWith("application/zip")   ||
                                  m.StartsWith("application/x-rar") ||
                                  m.StartsWith("application/x-7z-compressed") => FileIconKind.Archive,
                       _ => FileIconKind.Generic
                   };
        }

        string ext = Path.GetExtension(filename).TrimStart('.').ToLowerInvariant();

        return ext switch
               {
                   // Image
                   "jpg" or "jpeg" or "png" or "gif" or "bmp" or "webp" or "svg" or "tiff" or "heic" => FileIconKind
                      .Image,

                   // Video
                   "mp4" or "mkv" or "avi" or "mov" or "wmv" or "webm" => FileIconKind.Video,

                   // Audio
                   "mp3" or "wav" or "flac" or "aac" or "ogg" or "m4a" => FileIconKind.Audio,

                   // PDF
                   "pdf" => FileIconKind.Pdf,

                   // Document
                   "doc" or "docx" or "odt" or "rtf" => FileIconKind.Document,

                   // Spreadsheet
                   "xls" or "xlsx" or "ods" or "csv" => FileIconKind.Spreadsheet,

                   // Archive
                   "zip" or "rar" or "7z" or "tar" or "gz" or "bz2" or "xz" => FileIconKind.Archive,

                   // Code
                   "cs"
                    or "py"
                    or "js"
                    or "ts"
                    or "json"
                    or "xml"
                    or "html"
                    or "css"
                    or "cpp"
                    or "c"
                    or "h"
                    or "java"
                    or "go"
                    or "rs" => FileIconKind.Code,

                   // Text
                   "txt" or "md" or "log" => FileIconKind.Text,

                   // Executable
                   "exe" or "dll" or "so" or "sh" or "bat" or "app" or "prg" or "ttp" or "tos" => FileIconKind
                      .Executable,

                   _ => FileIconKind.Generic
               };
    }
}
