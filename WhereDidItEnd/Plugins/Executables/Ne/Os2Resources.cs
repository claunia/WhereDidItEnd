//
// Os2Resources.cs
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

namespace WhereDidItEnd.Plugins.Executables.Ne;

/// <summary>
///     OS/2 resource types used in NE executables
/// </summary>
public enum ResourceTypes : ushort
{
    /// <summary>mouse pointer shape</summary>
    RT_POINTER      = 1,
    /// <summary>bitmap</summary>
    RT_BITMAP       = 2,
    /// <summary>menu template</summary>
    RT_MENU         = 3,
    /// <summary>dialog template</summary>
    RT_DIALOG       = 4,
    /// <summary>string tables</summary>
    RT_STRING       = 5,
    /// <summary>font directory</summary>
    RT_FONTDIR      = 6,
    /// <summary>font</summary>
    RT_FONT         = 7,
    /// <summary>accelerator tables</summary>
    RT_ACCELTABLE   = 8,
    /// <summary>binary data</summary>
    RT_RCDATA       = 9,
    /// <summary>error msg     tables</summary>
    RT_MESSAGE      = 10,
    /// <summary>dialog include file name</summary>
    RT_DLGINCLUDE   = 11,
    /// <summary>key to vkey tables</summary>
    RT_VKEYTBL      = 12,
    /// <summary>key to UGL tables</summary>
    RT_KEYTBL       = 13,
    /// <summary>glyph to character tables</summary>
    RT_CHARTBL      = 14,
    /// <summary>screen display information</summary>
    RT_DISPLAYINFO  = 15,
    /// <summary>function key area short form</summary>
    RT_FKASHORT     = 16,
    /// <summary>function key area long form</summary>
    RT_FKALONG      = 17,
    /// <summary>Help table for IPFC</summary>
    RT_HELPTABLE    = 18,
    /// <summary>Help subtable for IPFC</summary>
    RT_HELPSUBTABLE = 19,
    /// <summary>DBCS uniq/font driver directory</summary>
    RT_FDDIR        = 20,
    /// <summary>DBCS uniq/font driver</summary>
    RT_FD           = 21
}

public static class Resources
{
    /// <summary>
    ///     Gets the name of a resource type according to its identifier
    /// </summary>
    /// <returns>The resource type name.</returns>
    /// <param name="id">Resource type identifier.</param>
    public static string IdToName(ushort id)
    {
        switch(id)
        {
            case (int)ResourceTypes.RT_POINTER:
                return "RT_POINTER";
            case (int)ResourceTypes.RT_BITMAP:
                return "RT_BITMAP";
            case (int)ResourceTypes.RT_MENU:
                return "RT_MENU";
            case (int)ResourceTypes.RT_DIALOG:
                return "RT_DIALOG";
            case (int)ResourceTypes.RT_STRING:
                return "RT_STRING";
            case (int)ResourceTypes.RT_FONTDIR:
                return "RT_FONTDIR";
            case (int)ResourceTypes.RT_FONT:
                return "RT_FONT";
            case (int)ResourceTypes.RT_ACCELTABLE:
                return "RT_ACCELTABLE";
            case (int)ResourceTypes.RT_RCDATA:
                return "RT_RCDATA";
            case (int)ResourceTypes.RT_MESSAGE:
                return "RT_MESSAGE";
            case (int)ResourceTypes.RT_DLGINCLUDE:
                return "RT_DLGINCLUDE";
            case (int)ResourceTypes.RT_VKEYTBL:
                return "RT_VKEYTBL";
            case (int)ResourceTypes.RT_KEYTBL:
                return "RT_KEYTBL";
            case (int)ResourceTypes.RT_CHARTBL:
                return "RT_CHARTBL";
            case (int)ResourceTypes.RT_DISPLAYINFO:
                return "RT_DISPLAYINFO";
            case (int)ResourceTypes.RT_FKASHORT:
                return "RT_FKASHORT";
            case (int)ResourceTypes.RT_FKALONG:
                return "RT_FKALONG";
            case (int)ResourceTypes.RT_HELPTABLE:
                return "RT_HELPTABLE";
            case (int)ResourceTypes.RT_HELPSUBTABLE:
                return "RT_HELPSUBTABLE";
            case (int)ResourceTypes.RT_FDDIR:
                return "RT_FDDIR";
            case (int)ResourceTypes.RT_FD:
                return "RT_FD";
            default:
                return $"{id}";
        }
    }
}