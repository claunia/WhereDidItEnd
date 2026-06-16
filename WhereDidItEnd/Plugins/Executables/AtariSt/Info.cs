//
// Info.cs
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

using WhereDidItEnd.Helpers;
using ClauniaEncoding = Claunia.Encoding.Encoding;

namespace WhereDidItEnd.Plugins.Executables.AtariSt;

public partial class AtariSt
{
    public string Information
    {
        get
        {
            var info = new List<string>();

            var flags   = (PrgFlags)(Header.flags & PF_FLAGS_MASK);
            var sharing = (PrgSharing)((Header.flags & PF_SHARE_MASK) >> 4);

            info.Add("Atari ST executable:");

            if(Header.mint == MINT_SIGNATURE) info.Add("MiNT executable");

            info.Add($"Text segment: {Header.text_len} bytes");
            info.Add($"Data segment: {Header.data_len} bytes");
            info.Add($"BSS segment: {Header.bss_len} bytes");
            info.Add($"Symbol table: {Header.symb_len} bytes");
            info.Add($"Flags: {flags}");
            info.Add($"Process sharing: {sharing}");
            info.Add($"{(Header.absflags == 0 ? "Has" : "Doesn't have")} fixups");

            if(_symbols != null && _symbols.Length > 0)
            {
                info.Add("Symbol table:");

                for(var i = 0; i < _symbols.Length; i++)
                {
                    string symbolName = StringHandlers.CToString(_symbols[i].name, ClauniaEncoding.AtariStEncoding);
                    info.Add($"  Symbol {i}: \"{symbolName}\", type {_symbols[i].type}, value {_symbols[i].value}");
                }
            }

            return string.Join("\n", info);
        }
    }
}