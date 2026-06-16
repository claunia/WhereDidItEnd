//
// LxPlugin.cs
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

using WhereDidItEnd.Plugins.Executables.Ne;

namespace WhereDidItEnd.Plugins.Executables.Lx;

public sealed class LxPlugin : IPlugin
{
    public string Name => "LX Plugin";

    public Guid UniqueId => new("d3e4f5a6-7b8c-4d9e-0f1a-2b3c4d5e6f7a");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            using(var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var header = new byte[2];

                // Check for MZ stub
                if(fs.Read(header, 0, 2) < 2 || header[0] != 0x4D || header[1] != 0x5A) return null;

                fs.Seek(0x3C, SeekOrigin.Begin);
                var offsetBytes = new byte[4];

                if(fs.Read(offsetBytes, 0, 4) < 4) return null;

                var lxOffset = BitConverter.ToUInt32(offsetBytes, 0);

                if(lxOffset >= fs.Length || lxOffset + 2 > fs.Length) return null;

                fs.Seek(lxOffset, SeekOrigin.Begin);
                var lxMagic = new byte[2];

                if(fs.Read(lxMagic, 0, 2) < 2) return null;

                // LX\0\0 (0x4C 0x58)
                if(lxMagic[0] != 0x4C || lxMagic[1] != 0x58) return null;
            }

            LX lx = await Task.Run(() => new LX(filePath), cancellationToken);

            if(!lx.Recognized) return null;

            byte[]? icon      = null;
            byte[]? thumbnail = null;

            // Try to extract icons from resources
            if(lx.neFormatResourceTable.types != null)
            {
                try
                {
                    (icon, thumbnail) = Os2IconHelper.ExtractIcons(lx.neFormatResourceTable);
                }
                catch {}
            }

            // Use fallback icon if extraction failed
            if(icon      == null) icon      = LoadFallbackIcon("icons/os2.png");
            if(thumbnail == null) thumbnail = LoadFallbackIcon("thumbnails/os2.png");

            return new PluginAnalysisResult(true, icon, thumbnail, lx.Information, BuildType(lx), GetMimeType(lx));
        }
        catch(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"LxPlugin error: {ex}");
            return null;
        }
    }

    static string BuildType(LX lx)
    {
        string moduleType = (lx.Header.module_flags & LX.ModuleFlags.VirtualDeviceDriver) != 0
                                ? "VxD"
                                : (lx.Header.module_flags & LX.ModuleFlags.PhysicalDeviceDriver) != 0
                                    ? "PDD"
                                    : (lx.Header.module_flags & LX.ModuleFlags.Library) != 0
                                        ? "DLL"
                                        : "executable";

        string baseType = lx.Header.os_type switch
                          {
                              LX.TargetOS.OS2 when (lx.Header.module_flags & LX.ModuleFlags.UsesPM) != 0 =>
                                  $"LX {moduleType} (OS/2 Presentation Manager)",
                              LX.TargetOS.OS2     => $"LX {moduleType} (OS/2 console)",
                              LX.TargetOS.Windows => $"LX {moduleType} (Windows 16-bit)",
                              LX.TargetOS.Win32   => $"LX {moduleType} (Windows 32-bit)",
                              LX.TargetOS.DOS     => $"LX {moduleType} (DOS)",
                              _                   => $"LX {moduleType} (Unknown OS)"
                          };

        if(!string.IsNullOrEmpty(lx.DosExtender)) baseType += $" ({lx.DosExtender})";

        return baseType;
    }

    static string GetMimeType(LX lx)
    {
        return lx.Header.os_type switch
               {
                   LX.TargetOS.OS2 => "application/x-lx-executable",
                   _               => "application/x-dosexec"
               };
    }

    static byte[]? LoadFallbackIcon(string assetPath)
    {
        try
        {
            var uri = new Uri($"avares://WhereDidItEnd/Assets/{assetPath}");
            using var stream = Avalonia.Platform.AssetLoader.Open(uri);
            using var ms     = new MemoryStream();
            stream.CopyTo(ms);
            return ms.ToArray();
        }
        catch { return null; }
    }
}