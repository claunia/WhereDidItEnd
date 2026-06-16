//
// AtariStPlugin.cs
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

namespace WhereDidItEnd.Plugins.Executables.AtariSt;

public sealed class AtariStPlugin : IPlugin
{
    public string Name => "Atari ST Plugin";

    public Guid UniqueId => new("a1b2c3d4-e5f6-7890-abcd-ef1234567890");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            var magic = new byte[2];

            using(FileStream fs = File.OpenRead(filePath))
            {
                if(fs.Read(magic, 0, 2) != 2) return null;
            }

            if(magic[0] != 0x60 || magic[1] != 0x1A) return null;

            AtariSt? atariSt = await Task.Run(() =>
                                              {
                                                  try
                                                  {
                                                      return new AtariSt(filePath);
                                                  }
                                                  catch
                                                  {
                                                      return null;
                                                  }
                                              },
                                              cancellationToken);

            if(atariSt == null || !atariSt.Recognized) return null;

            byte[]? icon      = atariSt.IconPng;
            byte[]? thumbnail = icon;

            if(icon == null) icon ??= LoadFallbackIcon("icons/atari.png");

            if(thumbnail == null) thumbnail ??= LoadFallbackIcon("thumbnails/atari.png");

            return new PluginAnalysisResult(true,
                                            icon,
                                            thumbnail,
                                            atariSt.Information,
                                            atariSt.Type,
                                            GetMimeType(atariSt));
        }
        catch
        {
            return null;
        }
    }

    static string GetMimeType(AtariSt atariSt) => "application/x-atari-st-executable";

    static byte[] LoadFallbackIcon(string assetPath)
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