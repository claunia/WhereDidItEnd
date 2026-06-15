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

namespace WhereDidItEnd.Plugins.Executables.Gem;

public static partial class GEM
{
    public enum ObjectColors : byte
    {
        White        = 0,
        Black        = 1,
        Red          = 2,
        Green        = 3,
        Blue         = 4,
        Cyan         = 5,
        Yellow       = 6,
        Magenta      = 7,
        LightGray    = 8,
        Gray         = 9,
        LightRed     = 10,
        LightGreen   = 11,
        LightBlue    = 12,
        LightCyan    = 13,
        LightYellow  = 14,
        LightMagenta = 15
    }

    public enum ObjectColorsRgb : uint
    {
        White        = 0x00FFFFFF,
        Black        = 0x00000000,
        Red          = 0x00FF0000,
        Green        = 0x0000FF00,
        Blue         = 0x000000FF,
        Cyan         = 0x0000FFFF,
        Yellow       = 0x00FFFF00,
        Magenta      = 0x00FF00FF,
        LightGray    = 0x00555555,
        Gray         = 0x00333333,
        LightRed     = 0x00FF3333,
        LightGreen   = 0x0033FF33,
        LightBlue    = 0x003333FF,
        LightCyan    = 0x0033FFFF,
        LightYellow  = 0x00FFFF33,
        LightMagenta = 0x00FF33FF
    }

    public enum ObjectFillPattern : byte
    {
        Hollow  = 0,
        Dither1 = 1,
        Dither2 = 2,
        Dither3 = 3,
        Dither4 = 4,
        Dither5 = 5,
        Dither6 = 6,
        Solid   = 7
    }

    [Flags]
    public enum ObjectFlags : ushort
    {
        Selectable = 0x0001,
        Default = 0x0002,
        Exit = 0x0004,
        Editable = 0x0008,
        Rbutton = 0x0010,
        Lastob = 0x0020,
        Touchexit = 0x0040,
        Hidetree = 0x0080,
        Indirect = 0x0100,
        Fl3Dind = 0x0200,
        EscCancel = 0x0200,
        Fl3DBak = 0x0400,
        BitButton = 0x0400,
        Fl3DAct = 0x0600,
        SubMenu = 0x0800,
        Scroller = 0x0800,
        Flag3D = 0x1000,
        UseColorCat = 0x2000,
        Fl3DBak2 = 0x4000,
        SubMenu2 = 0x8000
    }

    public enum ObjectFont : short
    {
        GdosProportional = 0,
        GdosMonospaced = 1,
        GdosBitmap = 2,
        System = 3,
        Small  = 5
    }

    public enum ObjectJustification : short
    {
        Left   = 0,
        Right  = 1,
        Center = 2
    }

    [Flags]
    public enum ObjectStates : ushort
    {
        Selected = 0x0001,
        Crossed = 0x0002,
        Checked = 0x0004,
        Disabled = 0x0008,
        Outlined = 0x0010,
        Shadowed = 0x0020,
        Whitebak = 0x0040,
        Draw3D = 0x0080,
        Highlighted = 0x0100,
        Unhighlighted = 0x0200,
        Underline = 0x0F00,
        Xstate = 0xF000
    }

    public enum ObjectTypes : short
    {
        G_BOX = 20,
        G_TEXT = 21,
        G_BOXTEXT = 22,
        G_IMAGE = 23,
        G_USERDEF = 24,
        G_IBOX = 25,
        G_BUTTON = 26,
        G_BOXCHAR = 27,
        G_STRING = 28,
        G_FTEXT = 29,
        G_FBOXTEXT = 30,
        G_ICON = 31,
        G_TITLE = 32,
        G_CICON = 33,
        G_SWBUTTON = 34,
        G_POPUP = 35,
        G_WINTITLE = 36,
        G_EDIT = 37,
        G_SHORTCUT = 38,
        G_SLIST = 39
    }

    public const ushort BorderColorMask = 0xF000;
    public const ushort TextColorMask = 0x0F00;
    public const ushort TransparentColor = 0x0080;
    public const ushort FillPatternMask = 0x0070;
    public const ushort InsideColorMask = 0x000F;
}
