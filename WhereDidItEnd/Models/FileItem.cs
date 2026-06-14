namespace WhereDidItEnd.Models;

public class FileItem
{
    public string Id       { get; set; } = string.Empty;
    public string Name     { get; set; } = string.Empty;
    public string Type     { get; set; } = "file"; // "file" or "folder"
    public string Size     { get; set; } = string.Empty;
    public string Modified { get; set; } = string.Empty;
    public string Icon     { get; set; } = "📄";
}