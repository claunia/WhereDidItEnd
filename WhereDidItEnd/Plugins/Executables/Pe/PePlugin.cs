//
// PePlugin.cs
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

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using WhereDidItEnd.Plugins.Executables.BeOS;

namespace WhereDidItEnd.Plugins.Executables.Pe
{
    public sealed class PePlugin : IPlugin
    {
        public string Name     => "PE Plugin";
        public Guid UniqueId   => new Guid("8f5a3c1b-9e4d-4c2a-bb6f-7e2d4a5c8b9f");

        public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
        {
            try
            {
                using(var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    byte[] header = new byte[2];
                    if(fs.Read(header, 0, 2) < 2 || header[0] != 0x4D || header[1] != 0x5A)
                        return null;
                }

                PE pe = await Task.Run(() => new PE(filePath), cancellationToken);

                if(!pe.Recognized)
                    return null;

                byte[] icon      = null;
                byte[] thumbnail = null;

                if(pe.WindowsResourcesRoot != null)
                {
                    (thumbnail, icon) = WindowsIconHelper.ExtractIconsFromResources(pe.WindowsResourcesRoot);
                }
                else if(pe.BeosResources != null)
                {
                    (thumbnail, icon) = IconHelper.ExtractIconsFromResources(pe.BeosResources);
                }

                if(icon == null || thumbnail == null)
                {
                    string iconName = pe.RequiredOperatingSystem.Name switch
                    {
                        "EFI"           => "efi",
                        "BeOS"          => "be",
                        "Xbox OS"       => "xbox",
                        _               => "windows"
                    };

                    icon      ??= LoadFallbackIcon($"icons/{iconName}.png");
                    thumbnail ??= LoadFallbackIcon($"thumbnails/{iconName}.png");
                }

                return new PluginAnalysisResult(true, icon, thumbnail, pe.Information, BuildType(pe), GetMimeType(pe));
            }
            catch(Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"PePlugin error: {ex}");
                return null;
            }
        }

        static string BuildType(PE pe)
        {
            string baseType = "Portable Executable (PE)";
            if(pe.RequiredOperatingSystem.Subsystem != null)
                baseType += $", {pe.RequiredOperatingSystem.Subsystem}";
            return baseType;
        }

        static string GetMimeType(PE pe)
        {
            return pe.RequiredOperatingSystem.Name switch
            {
                "EFI" => "application/x-efi",
                _     => "application/x-dosexec"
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
}
