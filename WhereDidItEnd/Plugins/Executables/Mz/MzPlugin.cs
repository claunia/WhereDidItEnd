//
// MzPlugin.cs
//
// Copyright © 2017-2026 Natalia Portillo <claunia@claunia.com>
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.

namespace WhereDidItEnd.Plugins.Executables.Mz;

public sealed class MzPlugin : IPlugin
{
    public string Name => "MZ Plugin";

    public Guid UniqueId => new("550e8400-e29b-41d4-a716-446655440011");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            // Quick magic-byte check before parsing
            var magic = new byte[2];

            using(FileStream fs = File.OpenRead(filePath))
            {
                if(fs.Read(magic, 0, 2) != 2) return null;
            }

            // MZ magic: 'M' (0x4D), 'Z' (0x5A)
            if(magic[0] != 0x4D || magic[1] != 0x5A) return null;

            // Check for extended executable formats that inherit MZ header
            // These should be handled by their respective plugins
            using(FileStream fs = File.OpenRead(filePath))
            {
                if(fs.Length >= 0x3E)
                {
                    fs.Seek(0x3C, SeekOrigin.Begin);
                    var offsetBytes = new byte[4];

                    if(fs.Read(offsetBytes, 0, 4) == 4)
                    {
                        var extOffset = BitConverter.ToUInt32(offsetBytes, 0);

                        if(extOffset > 0 && extOffset + 2 <= fs.Length)
                        {
                            fs.Seek(extOffset, SeekOrigin.Begin);
                            var extMagic = new byte[2];

                            if(fs.Read(extMagic, 0, 2) == 2)
                            {
                                // Skip if this is NE, LE, LX, or PE
                                if(extMagic[0] == 0x4E && extMagic[1] == 0x45 || // NE
                                   extMagic[0] == 0x4C && extMagic[1] == 0x45 || // LE
                                   extMagic[0] == 0x4C && extMagic[1] == 0x58 || // LX
                                   extMagic[0] == 0x50 && extMagic[1] == 0x45)   // PE
                                    return null;
                            }
                        }
                    }
                }
            }

            MZ? mz = await Task.Run(() =>
                                    {
                                        try
                                        {
                                            return new MZ(filePath);
                                        }
                                        catch
                                        {
                                            return null;
                                        }
                                    },
                                    cancellationToken);

            if(mz == null || !mz.Recognized) return null;

            byte[]? icon = mz.IconPng;

            if(icon == null && mz.Type.StartsWith("DOS"))
            {
                // Use default DOS icon for plain DOS executables without extracted icons
                try
                {
                    string dosIconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "icons", "dos.png");
                    if(File.Exists(dosIconPath)) icon = await File.ReadAllBytesAsync(dosIconPath, cancellationToken);
                }
                catch
                {
                    // Continue without icon if loading fails
                }
            }

            byte[]? thumbnail = icon;

            if(thumbnail == null && mz.Type.StartsWith("DOS"))
            {
                // Use default DOS thumbnail for plain DOS executables without extracted thumbnails
                try
                {
                    string dosThumbnailPath = Path.Combine(AppContext.BaseDirectory, "Assets", "thumbnails", "dos.png");

                    if(File.Exists(dosThumbnailPath))
                        thumbnail = await File.ReadAllBytesAsync(dosThumbnailPath, cancellationToken);
                }
                catch
                {
                    // Continue without thumbnail if loading fails
                }
            }

            return new PluginAnalysisResult(true,
                                            icon,
                                            thumbnail,
                                            BuildInformation(mz),
                                            BuildType(mz),
                                            GetMimeType(mz));
        }
        catch
        {
            return null;
        }
    }

    private static string BuildType(MZ mz)
    {
        string baseType = mz.Type;

        if(baseType.StartsWith("GEM") || baseType.StartsWith("MagiC")) return baseType;

        if(mz.DosExtender != null) return $"{baseType}, {mz.DosExtender}";

        return baseType;
    }

    private static string BuildInformation(MZ mz)
    {
        var parts = new List<string>();

        if(mz.Architectures.Any()) parts.Add($"Architecture: {string.Join(", ", mz.Architectures)}");

        if(!string.IsNullOrEmpty(mz.RequiredOperatingSystem.Name)) parts.Add($"OS: {mz.RequiredOperatingSystem.Name}");

        if(mz.DosExtender != null && !mz.Type.StartsWith("GEM") && !mz.Type.StartsWith("MagiC"))
            parts.Add($"DOS Extender: {mz.DosExtender}");

        if(mz.ResourceObjectRoots != null && mz.ResourceHeader.HasValue)
        {
            parts.Add($"GEM Resources: {mz.ResourceObjectRoots.Length} tree(s), {mz.ResourceHeader.Value.rsh_nobs} object(s)");
        }

        if(!string.IsNullOrEmpty(mz.Information)) parts.Add(mz.Information);

        return string.Join(", ", parts);
    }

    private static string GetMimeType(MZ mz)
    {
        if(mz.Type.StartsWith("GEM") || mz.Type.StartsWith("MagiC")) return "application/x-gem";

        return "application/x-dosexec";
    }
}