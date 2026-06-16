//
// NePlugin.cs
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

namespace WhereDidItEnd.Plugins.Executables.Ne;

public sealed class NePlugin : IPlugin
{
    public string Name => "NE Plugin";

    public Guid UniqueId => new("a1b2c3d4-e5f6-4a5b-9c8d-7e6f5a4b3c2d");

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

                var neOffset = BitConverter.ToUInt32(offsetBytes, 0);

                if(neOffset >= fs.Length || neOffset + 2 > fs.Length) return null;

                fs.Seek(neOffset, SeekOrigin.Begin);
                var neMagic = new byte[2];

                if(fs.Read(neMagic, 0, 2) < 2 || neMagic[0] != 0x4E || neMagic[1] != 0x45) return null;
            }

            NE ne = await Task.Run(() => new NE(filePath), cancellationToken);

            if(!ne.Recognized) return null;

            byte[] icon      = null;
            byte[] thumbnail = null;

            if(ne.Resources.types != null)
            {
                switch(ne.Header.target_os)
                {
                    case NE.TargetOS.OS2:
                        (thumbnail, icon) = Os2IconHelper.ExtractIcons(ne.Resources);

                        break;
                    case NE.TargetOS.Windows:
                    case NE.TargetOS.Win32:
                    case NE.TargetOS.Unknown:
                        (thumbnail, icon) = WindowsIconHelper.ExtractIcons(ne.Resources);

                        break;
                }
            }

            if(icon == null || thumbnail == null)
            {
                string iconName = ne.Header.target_os switch
                                  {
                                      NE.TargetOS.OS2                        => "os2_16",
                                      NE.TargetOS.DOS or NE.TargetOS.Borland => "dos",
                                      _ => ne.RequiredOperatingSystem.Name switch
                                           {
                                               "Windows" => "windows",
                                               "DOS"     => "dos",
                                               _         => "windows"
                                           }
                                  };

                icon      ??= LoadFallbackIcon($"icons/{iconName}.png");
                thumbnail ??= LoadFallbackIcon($"thumbnails/{iconName}.png");
            }

            return new PluginAnalysisResult(true, icon, thumbnail, ne.Information, BuildType(ne), GetMimeType(ne));
        }
        catch(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"NePlugin error: {ex}");
            return null;
        }
    }

    static string BuildType(NE ne)
    {
        string baseType = ne.Header.target_os switch
                          {
                              NE.TargetOS.OS2 => $"NE executable (OS/2 {ne.Header.os_major}.{ne.Header.os_minor})",
                              NE.TargetOS.Windows =>
                                  $"NE executable (Windows {ne.Header.os_major}.{ne.Header.os_minor})",
                              NE.TargetOS.Win32   => "NE executable (Win32)",
                              NE.TargetOS.DOS     => "NE executable (DOS)",
                              NE.TargetOS.Borland => "NE executable (DOS, Borland Operating System Services)",
                              _                   => $"NE executable (Unknown TargetOS {(byte)ne.Header.target_os})"
                          };

        if(ne.RequiredOperatingSystem.Subsystem != null) baseType += $", {ne.RequiredOperatingSystem.Subsystem}";

        return baseType;
    }

    static string GetMimeType(NE ne)
    {
        return ne.Header.target_os switch
               {
                   NE.TargetOS.OS2                                                 => "application/x-os2-executable",
                   NE.TargetOS.Windows or NE.TargetOS.Win32 or NE.TargetOS.Unknown => "application/x-ms-ne-executable",
                   NE.TargetOS.DOS or NE.TargetOS.Borland                          => "application/x-dosexec",
                   _                                                               => "application/x-dosexec"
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