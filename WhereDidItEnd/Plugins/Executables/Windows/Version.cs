//
// Version.cs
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

namespace WhereDidItEnd.Plugins.Executables.Windows
{
    public static class Version
    {
        public static string TypeToString(VersionFileType type, VersionFileSubtype subtype)
        {
            return type switch
            {
                VersionFileType.DRV => subtype switch
                {
                    VersionFileSubtype.DRV_PRINTER       => "Printer driver",
                    VersionFileSubtype.DRV_KEYBOARD      => "Keyboard driver",
                    VersionFileSubtype.DRV_LANGUAGE      => "Language driver",
                    VersionFileSubtype.DRV_DISPLAY       => "Display driver",
                    VersionFileSubtype.DRV_MOUSE         => "Mouse driver",
                    VersionFileSubtype.DRV_NETWORK       => "Network driver",
                    VersionFileSubtype.DRV_SYSTEM        => "System driver",
                    VersionFileSubtype.DRV_INSTALLABLE   => "Installable driver",
                    VersionFileSubtype.DRV_SOUND         => "Sound driver",
                    VersionFileSubtype.DRV_COMM          => "Communications driver",
                    VersionFileSubtype.DRV_INPUTMETHOD   => "Input method driver",
                    VersionFileSubtype.DRV_VERSIONED_PRINTER => "Versioned printer driver",
                    _ => "Driver"
                },
                VersionFileType.FONT => subtype switch
                {
                    VersionFileSubtype.FONT_RASTER   => "Raster font",
                    VersionFileSubtype.FONT_VECTOR   => "Vector font",
                    VersionFileSubtype.FONT_TRUETYPE => "TrueType font",
                    _ => "Font"
                },
                VersionFileType.APP        => "Application",
                VersionFileType.DLL        => "Library",
                VersionFileType.STATICLIB  => "Static library",
                VersionFileType.VXD        => "Virtual device driver",
                VersionFileType.UNKNOWN    => "Unknown",
                _                          => "Unknown"
            };
        }

        public static string OsToString(VersionFileOS os)
        {
            return os switch
            {
                VersionFileOS.DOS       => "MS-DOS",
                VersionFileOS.NT        => "Windows NT",
                VersionFileOS.WINDOWS32 => "Windows 32-bit",
                VersionFileOS.OS232     => "OS/2 32-bit",
                _                       => "Unknown"
            };
        }
    }
}
