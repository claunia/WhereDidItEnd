//
// Structs.cs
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

using System.Runtime.InteropServices;

namespace WhereDidItEnd.Plugins.Executables.Gem;

public static partial class GEM
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct GemResourceHeader
    {
        public ushort rsh_vrsn;
        public ushort rsh_object;
        public ushort rsh_tedinfo;
        public ushort rsh_iconblk;
        public ushort rsh_bitblk;
        public ushort rsh_frstr;
        public ushort rsh_string;
        public ushort rsh_imdata;
        public ushort rsh_frimg;
        public ushort rsh_trindex;
        public ushort rsh_nobs;
        public ushort rsh_ntree;
        public ushort rsh_nted;
        public ushort rsh_nib;
        public ushort rsh_nbb;
        public ushort rsh_nstring;
        public ushort rsh_nimages;
        public ushort rsh_rssize;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct MagiCResourceHeader
    {
        public ushort rsh_vrsn;
        public ushort rsh_extvrsn;
        public uint rsh_object;
        public uint rsh_tedinfo;
        public uint rsh_iconblk;
        public uint rsh_bitblk;
        public uint rsh_frstr;
        public uint rsh_string;
        public uint rsh_imdata;
        public uint rsh_frimg;
        public uint rsh_trindex;
        public uint rsh_nobs;
        public uint rsh_ntree;
        public uint rsh_nted;
        public uint rsh_nib;
        public uint rsh_nbb;
        public uint rsh_nstring;
        public uint rsh_nimages;
        public uint rsh_rssize;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct GemResourceExtension
    {
        public uint filesize;
        public int color_ic;
        public int end_extensions;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ObjectNode
    {
        public short ob_next;
        public short ob_head;
        public short ob_tail;
        public short ob_type;
        public ushort ob_flags;
        public ushort ob_state;
        public uint ob_spec;
        public ushort ob_x;
        public ushort ob_y;
        public ushort ob_width;
        public ushort ob_height;
    }

    public class TreeObjectNode
    {
        public ApplicationBlock ApplicationBlock;
        public BitmapBlock BitBlock;
        public TreeObjectNode child;
        public ColorIcon ColorIcon;
        public uint data;
        public ObjectFlags flags;
        public ushort height;
        public Icon IconBlock;
        public TreeObjectNode sibling;
        public ObjectStates state;
        public string String;
        public TextBlock TedInfo;
        public ObjectTypes type;
        public ushort width;
        public ushort x;
        public ushort y;
    }

    public class TextBlock
    {
        public ObjectColors BorderColor;
        public ObjectFillPattern Fill;
        public ObjectFont Font;
        public ObjectColors InsideColor;
        public ObjectJustification Justification;
        public string Template;
        public string Text;
        public ObjectColors TextColor;
        public ushort Thickness;
        public bool Transparency;
        public string Validation;
    }

    public class BitmapBlock
    {
        public ObjectColors Color;
        public byte[] Data;
        public uint Height;
        public uint Width;
        public ushort X;
        public ushort Y;
    }

    public class Icon
    {
        public ObjectColors BackgroundColor;
        public char Character;
        public ushort CharX;
        public ushort CharY;
        public byte[] Data;
        public ObjectColors ForegroundColor;
        public uint Height;
        public byte[] Mask;
        public string Text;
        public ushort TextHeight;
        public ushort TextWidth;
        public ushort TextX;
        public ushort TextY;
        public uint Width;
        public ushort X;
        public ushort Y;
    }

    public class ColorIconPlane
    {
        public byte[] Data;
        public byte[] Mask;
        public ushort Planes;
        public byte[] SelectedData;
        public byte[] SelectedMask;
    }

    public class ColorIcon
    {
        public ColorIconPlane[] Color;
        public Icon Monochrome;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct TedInfo
    {
        public uint te_ptext;
        public uint te_ptmplt;
        public uint te_pvalid;
        public ushort te_font;
        public ushort te_fontid;
        public ushort te_just;
        public ushort te_color;
        public ushort te_fontsize;
        public ushort te_thickness;
        public ushort te_txtlen;
        public ushort te_tmplen;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct IconBlock
    {
        public uint ib_pmask;
        public uint ib_pdata;
        public uint ib_ptext;
        public ushort ib_char;
        public ushort ib_xchar;
        public ushort ib_ychar;
        public ushort ib_xicon;
        public ushort ib_yicon;
        public ushort ib_wicon;
        public ushort ib_hicon;
        public ushort ib_xtext;
        public ushort ib_ytext;
        public ushort ib_wtext;
        public ushort ib_htext;
        public ushort empty;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct BitBlock
    {
        public uint bi_pdata;
        public ushort bi_wb;
        public ushort bi_hl;
        public ushort bi_x;
        public ushort bi_y;
        public ushort bi_color;
        public ushort empty;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ApplicationBlock
    {
        public uint ab_code;
        public uint ab_parm;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ParameterBlock
    {
        public uint pb_tree;
        public ushort pb_obj;
        public ushort pb_prevstate;
        public ushort pb_currstate;
        public ushort pb_x;
        public ushort pb_y;
        public ushort pb_w;
        public ushort pb_h;
        public ushort pb_xc;
        public ushort pb_yc;
        public ushort pb_wc;
        public ushort pb_hc;
        public ushort pb_parm_low;
        public ushort pb_parm_high;
        public ushort empty;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ColorIconBlock
    {
        public ushort num_planes;
        public uint col_data;
        public uint col_mask;
        public uint sel_data;
        public uint sel_mask;
        public uint next_res;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct PopInfoBlock
    {
        public uint tree;
        public ushort obnum;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct SwInfoBlock
    {
        public uint str;
        public ushort num;
        public ushort maxnum;
    }
}
