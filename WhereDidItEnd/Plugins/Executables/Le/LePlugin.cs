//
// LePlugin.cs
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

namespace WhereDidItEnd.Plugins.Executables.Le;

public sealed class LePlugin : IPlugin
{
    public string Name => "LE Plugin";

    public Guid UniqueId => new("c2d3e4f5-6a7b-4c8d-9e0f-1a2b3c4d5e6f");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            using(var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var header = new byte[2];

                if(fs.Read(header, 0, 2) < 2 || header[0] != 0x4D || header[1] != 0x5A) return null;

                fs.Seek(0x3C, SeekOrigin.Begin);
                var offsetBytes = new byte[4];

                if(fs.Read(offsetBytes, 0, 4) < 4) return null;

                var leOffset = BitConverter.ToUInt32(offsetBytes, 0);

                if(leOffset >= fs.Length || leOffset + 4 > fs.Length) return null;

                fs.Seek(leOffset, SeekOrigin.Begin);
                var leMagic = new byte[4];

                if(fs.Read(leMagic, 0, 4) < 4) return null;

                // LE\0\0
                if(leMagic[0] != 0x4C || leMagic[1] != 0x45 || leMagic[2] != 0x00 || leMagic[3] != 0x00) return null;
            }

            LE le = await Task.Run(() => new LE(filePath), cancellationToken);

            if(!le.Recognized) return null;

            byte[] icon      = null;
            byte[] thumbnail = null;

            // LE files typically don't have icons in resources; use fallback
            if(icon == null || thumbnail == null)
            {
                string iconName = le.Header.os_type switch
                                  {
                                      (ushort)LE.TargetOS.OS2                                       => "os2_16",
                                      (ushort)LE.TargetOS.Windows or (ushort)LE.TargetOS.Windows386 => "windows",
                                      _                                                             => "dos"
                                  };

                icon      ??= LoadFallbackIcon($"icons/{iconName}.png");
                thumbnail ??= LoadFallbackIcon($"thumbnails/{iconName}.png");
            }

            return new PluginAnalysisResult(true, icon, thumbnail, le.Information, BuildType(le), GetMimeType(le));
        }
        catch(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"LePlugin error: {ex}");
            return null;
        }
    }

    static string BuildType(LE le)
    {
        var moduleType = (LE.ModuleType)(le.Header.module_flags & 0x38000);
        var targetOS   = (LE.TargetOS)le.Header.os_type;

        string baseType = targetOS switch
                          {
                              LE.TargetOS.OS2 => moduleType == LE.ModuleType.Dll
                                                     ? "LE executable (OS/2), DLL"
                                                     : "LE executable (OS/2)",
                              LE.TargetOS.Windows => moduleType == LE.ModuleType.Dll
                                                         ? "LE executable (Windows), DLL"
                                                         : "LE executable (Windows)",
                              LE.TargetOS.Windows386 => moduleType switch
                                                        {
                                                            LE.ModuleType.Vdd => "LE executable (Windows 386 VxD)",
                                                            LE.ModuleType.Pdd => "LE executable (Windows 386 PDD)",
                                                            _                 => "LE executable (Windows 386)"
                                                        },
                              LE.TargetOS.DOS4x => "LE executable (DOS 4.x)",
                              _                 => "LE executable (Unknown OS)"
                          };

        if(!string.IsNullOrEmpty(le.DosExtender)) baseType += $" ({le.DosExtender} DOS extender)";

        return baseType;
    }

    static string GetMimeType(LE le)
    {
        return le.Header.os_type switch
               {
                   (ushort)LE.TargetOS.OS2 => "application/x-os2-executable",
                   _                       => "application/x-dosexec"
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