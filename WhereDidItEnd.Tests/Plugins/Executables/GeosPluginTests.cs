//
// GeosPluginTests.cs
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

using WhereDidItEnd.Plugins.Executables.Geos;
using Xunit;

namespace WhereDidItEnd.Tests.Plugins.Executables;

public class GeosPluginTests
{
    static string GetTestFilePath(string fileName) =>
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "executable", "geos", fileName);

    [Fact]
    public async Task Geos12()
    {
        string filePath = GetTestFilePath("geos12.geo");
        if(!File.Exists(filePath)) return;

        var plugin = new GeosPlugin();
        var result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("GEOS", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task Geos20()
    {
        string filePath = GetTestFilePath("geos20.geo");
        if(!File.Exists(filePath)) return;

        var plugin = new GeosPlugin();
        var result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("GEOS", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task Geos31()
    {
        string filePath = GetTestFilePath("geos31.geo");
        if(!File.Exists(filePath)) return;

        var plugin = new GeosPlugin();
        var result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("GEOS", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task Geos32()
    {
        string filePath = GetTestFilePath("geos32.geo");
        if(!File.Exists(filePath)) return;

        var plugin = new GeosPlugin();
        var result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("GEOS", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task Geos41()
    {
        string filePath = GetTestFilePath("geos41.geo");
        if(!File.Exists(filePath)) return;

        var plugin = new GeosPlugin();
        var result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("GEOS", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }
}
