//
// Consts.cs
//
// Copyright © 2017-2026 Natalia Portillo <claunia@claunia.com>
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

namespace WhereDidItEnd.Plugins.Executables.Geos;

public partial class Geos
{
    const uint GEOS_ID  = 0x53CF45C7;
    const uint GEOS2_ID = 0x53C145C7;

    const int GEOS_TOKENLEN = 4;
    const int GEOS_LONGNAME = 36;
    const int GEOS_INFO     = 100;
    const int GEOS_FNAME    = 8;
    const int GEOS_FEXT     = 4;

    const byte VMT_MONIKER_LIST = 0x80;
    const byte VMT_GSTRING      = 0x40;

    const byte GR_END_GSTRING       = 0x00;
    const byte GR_DRAW_BITMAP       = 0x50;
    const byte GR_DRAW_BITMAP_CP    = 0x51;
    const byte GR_DRAW_BITMAP_CP_V1 = 0x1A; // GEOS 1.x uses different opcode numbering
    const byte GSE_BITMAP_SLICE     = 0x54;

    const byte BMT_PALETTE     = 0x40;
    const byte BMT_HUGE        = 0x20;
    const byte BMT_MASK        = 0x10;
    const byte BMT_COMPLEX     = 0x08;
    const byte BMT_FORMAT_MASK = 0x07;

    const byte BMC_UNCOMPACTED = 0;
    const byte BMC_PACKBITS    = 1;
    const byte BMC_LZG         = 2;
}