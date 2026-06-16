//
// GeosPlugin.cs
//
// Author:
//       Natalia Portillo <claunia@claunia.com>
//
// Copyright (c) 2017-2018 Copyright © Claunia.com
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

namespace WhereDidItEnd.Plugins.Executables.Geos;

public sealed class GeosPlugin : IPlugin
{
    public string Name => "GEOS Plugin";

    public Guid UniqueId => new("e5f6a7b8-9c0d-1e2f-3a4b-5c6d7e8f9a0b");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            using(var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var magic = new byte[4];

                if(fs.Read(magic, 0, 4) < 4) return null;

                uint magicVal = BitConverter.ToUInt32(magic, 0);

                // Check for GEOS v1 or v2 magic
                if(magicVal != 0x53CF45C7 && magicVal != 0x53C145C7) return null;
            }

            Geos geos = await Task.Run(() => new Geos(filePath), cancellationToken);

            if(!geos.Recognized) return null;

            byte[]? icon = geos.Icon;
            byte[]? thumbnail = geos.Thumbnail;

            // Use fallback icons if extraction failed
            if(icon == null) icon = LoadFallbackIcon("icons/geos.png");
            if(thumbnail == null) thumbnail = LoadFallbackIcon("thumbnails/geos.png");

            return new PluginAnalysisResult(true, icon, thumbnail, geos.Information, BuildType(geos), GetMimeType(geos));
        }
        catch
        {
            return null;
        }
    }

    static string BuildType(Geos geos)
    {
        return geos.Type;
    }

    static string GetMimeType(Geos geos)
    {
        return "application/x-geos-executable";
    }

    static byte[]? LoadFallbackIcon(string assetPath)
    {
        try
        {
            string basePath = AppDomain.CurrentDomain.BaseDirectory;
            string fullPath = Path.Combine(basePath, "Assets", assetPath);

            if(File.Exists(fullPath)) return File.ReadAllBytes(fullPath);
        }
        catch {}

        return null;
    }
}
