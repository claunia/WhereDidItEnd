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

namespace WhereDidItEnd.Plugins.Executables.Windows
{
    public enum ResourceTypes : ushort
    {
        RT_ACCELERATOR  = 9,
        RT_ANICURSOR    = 21,
        RT_ANIICON      = 22,
        RT_BITMAP       = 2,
        RT_CURSOR       = 1,
        RT_DIALOG       = 5,
        RT_DIALOGEX     = 18,
        RT_DLGINCLUDE   = 17,
        RT_DLGINIT      = 240,
        RT_FONT         = 8,
        RT_FONTDIR      = 7,
        RT_GROUP_CURSOR = 12,
        RT_GROUP_ICON   = 14,
        RT_HTML         = 23,
        RT_ICON         = 3,
        RT_MANIFEST     = 24,
        RT_MENU         = 4,
        RT_MENUEX       = 15,
        RT_MESSAGETABLE = 11,
        RT_NEWBITMAP    = RT_NEW | RT_BITMAP,
        RT_PLUGPLAY     = 19,
        RT_RCDATA       = 10,
        RT_STRING       = 6,
        RT_TOOLBAR      = 241,
        RT_VERSION      = 16,
        RT_VXD          = 20,
        RT_NEW          = 0x2000
    }

    [Flags]
    public enum VersionFileFlags : uint
    {
        DEBUG        = 0x0001,
        INFOINFERRED = 0x0010,
        PATCHED      = 0x0004,
        PRERELEASE   = 0x0002,
        PRIVATEBUILD = 0x0008,
        SPECIALBUILD = 0x0020
    }

    public enum VersionFileOS : uint
    {
        DOS       = 0x00000001,
        NT        = 0x00040000,
        WINDOWS32 = 0x00000004,
        OS232     = 0x00000003
    }

    public enum VersionFileType : uint
    {
        UNKNOWN  = 0,
        APP      = 1,
        DLL      = 2,
        DRV      = 3,
        FONT     = 4,
        VXD      = 5,
        STATICLIB = 7
    }

    public enum VersionFileSubtype : uint
    {
        UNKNOWN           = 0,
        DRV_PRINTER       = 1,
        DRV_KEYBOARD      = 2,
        DRV_LANGUAGE      = 3,
        DRV_DISPLAY       = 4,
        DRV_MOUSE         = 5,
        DRV_NETWORK       = 6,
        DRV_SYSTEM        = 7,
        DRV_INSTALLABLE   = 8,
        DRV_SOUND         = 9,
        DRV_COMM          = 10,
        DRV_INPUTMETHOD   = 11,
        DRV_VERSIONED_PRINTER = 12,
        FONT_RASTER       = 1,
        FONT_VECTOR       = 2,
        FONT_TRUETYPE     = 3
    }
}
