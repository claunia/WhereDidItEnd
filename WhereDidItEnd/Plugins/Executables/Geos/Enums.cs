//
// Enums.cs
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

using System;

namespace WhereDidItEnd.Plugins.Executables.Geos;

public partial class Geos
{
    [Flags]
    enum Attributes : ushort
    {
        GA_PROCESS = 0x8000,
        GA_LIBRARY = 0x4000,
        GA_DRIVER = 0x2000,
        GA_KEEP_FILE_OPEN = 0x1000,
        GA_SYSTEM = 0x0800,
        GA_MULTI_LAUNCHABLE = 0x0400,
        GA_APPLICATION = 0x0200,
        GA_DRIVER_INITIALIZED = 0x0100,
        GA_LIBRARY_INITIALIZED = 0x0080,
        GA_GEODE_INITIALIZED = 0x0040,
        GA_USES_COPROC = 0x0020,
        GA_REQUIRES_COPROC = 0x0010,
        GA_HAS_GENERAL_CONSUMER_MODE = 0x0008,
        GA_ENTRY_POINTS_IN_C = 0x0004
    }

    enum FileType : ushort
    {
        GFT_EXECUTABLE = 0,
        GFT_VM = 1
    }

    enum FileType2 : ushort
    {
        GFT_NOT_GEOS_FILE = 0,
        GFT_EXECUTABLE = 1,
        GFT_VM = 2,
        GFT_DATA = 3,
        GFT_DIRECTORY = 4,
        GFT_LINK = 5
    }

    enum ApplicationType : ushort
    {
        Application = 1,
        Library = 2,
        Driver = 3
    }

    enum ManufacturerId : ushort
    {
        GeoWorks = 0,
        App = 1,
        Palm = 2,
        Wizard = 3,
        CreativeLabs = 4,
        DosLauncher = 5,
        AmericaOnline = 6,
        Intuit = 7,
        Sdk = 8,
        Agd = 9,
        Generic = 10,
        Tbd = 11,
        Socket = 12
    }

    [Flags]
    enum SegmentFlags : ushort
    {
        HF_FIXED = 0x0080,
        HF_SHARABLE = 0x0040,
        HF_DISCARDABLE = 0x0020,
        HF_SWAPABLE = 0x0010,
        HF_LMEM = 0x0008,
        HF_DISCARDED = 0x0002,
        HF_SWAPPED = 0x0001,
        HF_STATIC = HF_DISCARDABLE | HF_SWAPABLE,
        HF_DYNAMIC = HF_SWAPABLE,
        HAF_ZERO_INIT = 0x8000,
        HAF_LOCK = 0x4000,
        HAF_NO_ERR = 0x2000,
        HAF_UI = 0x1000,
        HAF_READ_ONLY = 0x0800,
        HAF_OBJECT_RESOURCE = 0x0400,
        HAF_CODE = 0x0200,
        HAF_CONFORMING = 0x0100
    }

    enum BMFormat : byte
    {
        BMF_MONO = 0,
        BMF_4BIT = 1,
        BMF_8BIT = 2,
        BMF_24BIT = 3,
        BMF_4CMYK = 4,
        BMF_3CMY = 5
    }

    enum DisplayClass : byte
    {
        DC_TEXT = 0,
        DC_GRAY_1 = 1,
        DC_GRAY_2 = 2,
        DC_GRAY_4 = 3,
        DC_GRAY_8 = 4,
        DC_COLOR_2 = 5,
        DC_COLOR_4 = 6,
        DC_COLOR_8 = 7,
        DC_CF_RGB = 8
    }

    enum DisplayAspectRatio : byte
    {
        DAR_NORMAL = 0,
        DAR_SQUISHED = 1,
        DAR_VERY_SQUISHED = 2,
        DAR_TV = 3
    }

    enum DisplaySize : byte
    {
        DS_TINY = 0,
        DS_STANDARD = 1,
        DS_LARGE = 2,
        DS_HUGE = 3
    }

    enum VMStyle : byte
    {
        VMS_TEXT = 0,
        VMS_ABBREV_TEXT = 1,
        VMS_GRAPHIC_TEXT = 2,
        VMS_ICON = 3,
        VMS_TOOL = 4
    }
}
