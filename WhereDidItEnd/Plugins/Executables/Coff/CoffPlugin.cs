//
// CoffPlugin.cs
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

namespace WhereDidItEnd.Plugins.Executables.Coff;

public sealed class CoffPlugin : IPlugin
{
    public string Name => "COFF Plugin";

    public Guid UniqueId => new("550e8400-e29b-41d4-a716-446655440022");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            COFF? coff = await Task.Run(() =>
                                        {
                                            try
                                            {
                                                return new COFF(filePath);
                                            }
                                            catch
                                            {
                                                return null;
                                            }
                                        },
                                        cancellationToken);

            if(coff == null || !coff.Recognized) return null;

            byte[]? icon = null;
            byte[]? thumbnail = null;
            string type = coff.Type;
            string mimeType = GetMimeType(coff);

            if(coff.IsDjgpp)
            {
                type = "DOS Executable (DJGPP)";
                mimeType = "application/x-dosexec";

                // Try to load DOS icon
                try
                {
                    string dosIconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "icons", "dos.png");
                    if(File.Exists(dosIconPath))
                    {
                        icon = await File.ReadAllBytesAsync(dosIconPath, cancellationToken);
                        thumbnail = icon;
                    }
                }
                catch
                {
                    // Continue without icon if loading fails
                }
            }

            return new PluginAnalysisResult(true, icon, thumbnail, BuildInformation(coff), type, mimeType);
        }
        catch
        {
            return null;
        }
    }

    private static string BuildInformation(COFF coff)
    {
        var parts = new List<string>();

        if(coff.Architectures.Any()) parts.Add($"Architecture: {string.Join(", ", coff.Architectures)}");

        if(!string.IsNullOrEmpty(coff.Information)) parts.Add(coff.Information);

        return string.Join(", ", parts);
    }

    private static string GetMimeType(COFF coff)
    {
        return coff.IsDjgpp ? "application/x-dosexec" : "application/x-coff";
    }
}
