//
// Resources.cs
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
    public static class Resources
    {
        public static string IdToName(ushort id)
        {
            return (id & 0x7FFF) switch
            {
                (ushort)ResourceTypes.RT_ACCELERATOR  => "RT_ACCELERATOR",
                (ushort)ResourceTypes.RT_ANICURSOR    => "RT_ANICURSOR",
                (ushort)ResourceTypes.RT_ANIICON      => "RT_ANIICON",
                (ushort)ResourceTypes.RT_BITMAP       => "RT_BITMAP",
                (ushort)ResourceTypes.RT_CURSOR       => "RT_CURSOR",
                (ushort)ResourceTypes.RT_DIALOG       => "RT_DIALOG",
                (ushort)ResourceTypes.RT_DIALOGEX     => "RT_DIALOGEX",
                (ushort)ResourceTypes.RT_DLGINCLUDE   => "RT_DLGINCLUDE",
                (ushort)ResourceTypes.RT_DLGINIT      => "RT_DLGINIT",
                (ushort)ResourceTypes.RT_FONT         => "RT_FONT",
                (ushort)ResourceTypes.RT_FONTDIR      => "RT_FONTDIR",
                (ushort)ResourceTypes.RT_GROUP_CURSOR => "RT_GROUP_CURSOR",
                (ushort)ResourceTypes.RT_GROUP_ICON   => "RT_GROUP_ICON",
                (ushort)ResourceTypes.RT_HTML         => "RT_HTML",
                (ushort)ResourceTypes.RT_ICON         => "RT_ICON",
                (ushort)ResourceTypes.RT_MANIFEST     => "RT_MANIFEST",
                (ushort)ResourceTypes.RT_MENU         => "RT_MENU",
                (ushort)ResourceTypes.RT_MENUEX       => "RT_MENUEX",
                (ushort)ResourceTypes.RT_MESSAGETABLE => "RT_MESSAGETABLE",
                (ushort)ResourceTypes.RT_PLUGPLAY     => "RT_PLUGPLAY",
                (ushort)ResourceTypes.RT_RCDATA       => "RT_RCDATA",
                (ushort)ResourceTypes.RT_STRING       => "RT_STRING",
                (ushort)ResourceTypes.RT_TOOLBAR      => "RT_TOOLBAR",
                (ushort)ResourceTypes.RT_VERSION      => "RT_VERSION",
                (ushort)ResourceTypes.RT_VXD          => "RT_VXD",
                var x                                 => $"{x}",
            };
        }
    }
}
