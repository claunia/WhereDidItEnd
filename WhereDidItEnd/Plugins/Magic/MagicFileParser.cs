using System.Globalization;
using System.Text;

namespace WhereDidItEnd.Plugins.Magic;

/// <summary>
///     Parses libmagic text-format magic files (.mgc source, not compiled).
///     Supports the full libmagic type set and parsing rules.
/// </summary>
internal static class MagicFileParser
{
    public static List<MagicEntry> ParseFile(string path, string sourceFileName)
    {
        var         result     = new List<MagicEntry>();
        string[]    lines      = File.ReadAllLines(path);
        var         levelStack = new MagicEntry?[256]; // Stack of entries by level
        MagicEntry? lastEntry  = null;

        for(var lineNum = 0; lineNum < lines.Length; lineNum++)
        {
            string line = lines[lineNum];

            // Skip blank lines
            if(string.IsNullOrWhiteSpace(line)) continue;

            // Skip comment lines (# at start of line after whitespace)
            string trimmed = line.TrimStart();

            if(trimmed.StartsWith("#", StringComparison.Ordinal)) continue;

            // Annotation lines (!:mime, !:ext, !:strength, etc.)
            if(trimmed.StartsWith("!:", StringComparison.Ordinal))
            {
                if(lastEntry != null) ParseAnnotation(trimmed, lastEntry);

                continue;
            }

            // Regular entry line
            MagicEntry? entry = ParseEntry(line, sourceFileName, lineNum + 1);

            if(entry == null) continue;

            lastEntry = entry;

            // Add to hierarchy
            if(entry.Level == 0)
            {
                result.Add(entry);
                levelStack[0] = entry;
            }
            else
            {
                // Find parent (previous level)
                if(entry.Level > 0 && levelStack[entry.Level - 1] != null)
                {
                    MagicEntry parent = levelStack[entry.Level - 1]!;
                    parent.Children.Add(entry);
                }

                levelStack[entry.Level] = entry;
            }
        }

        return result;
    }

    private static MagicEntry? ParseEntry(string line, string sourceFileName, int lineNum)
    {
        var entry = new MagicEntry
        {
            SourceFile = sourceFileName,
            LineNumber = lineNum
        };

        // Parse leading > and & characters
        var idx = 0;
        while(idx < line.Length && line[idx] == '>') idx++;
        entry.Level = idx;

        var isRelativeOffset = false;

        if(idx < line.Length && line[idx] == '&')
        {
            isRelativeOffset = true;
            idx++;
        }

        // Tokenize: offset type operator value message
        List<string> tokens = TokenizeLine(line, idx);

        if(tokens.Count < 2) return null; // Need at least offset and type

        // Parse offset
        try
        {
            entry.Offset = ParseOffset(tokens[0], isRelativeOffset);
        }
        catch
        {
            return null;
        }

        // Parse type
        try
        {
            entry.Type = ParseType(tokens[1]);
        }
        catch
        {
            return null;
        }

        // Special handling for 'name' and 'use' keywords
        if(entry.Type.Kind == MagicTypeKind.Name)
        {
            // For name definitions: 0 name identifier message...
            if(tokens.Count > 2) entry.NameDefinition = tokens[2];

            // Name entries always match (implicit 'x' operator)
            entry.Operator = MagicOperator.Always;

            // Parse message (everything after identifier)
            if(tokens.Count > 3)
                entry.MessageTemplate = AppendTrailingWhitespace(line, string.Join(" ", tokens.Skip(3)));

            return entry;
        }

        if(entry.Type.Kind == MagicTypeKind.Use)
        {
            // For use references: >0 use identifier
            // A leading '^' (or '\^', if the tokenizer preserved the backslash escape)
            // means the named subroutine - and everything it in turn uses/indirects
            // into - is evaluated with big/little-endian numeric types swapped.
            if(tokens.Count > 2)
            {
                string target = tokens[2];

                if(target.StartsWith("\\^", StringComparison.Ordinal))
                {
                    entry.UseFlipEndian = true;
                    target              = target[2..];
                }
                else if(target.StartsWith('^'))
                {
                    entry.UseFlipEndian = true;
                    target              = target[1..];
                }

                entry.UseTarget = target;
            }

            return entry;
        }

        if(entry.Type.Kind == MagicTypeKind.Clear || entry.Type.Kind == MagicTypeKind.Default)
        {
            // clear and default always have operator "x" (tokens[2]); any remaining
            // tokens form the optional message, same as the general case below.
            if(tokens.Count > 3)
                entry.MessageTemplate = AppendTrailingWhitespace(line, string.Join(" ", tokens.Skip(3)));

            entry.Operator = MagicOperator.Always;

            return entry;
        }

        // Parse operator and value (if present)
        if(tokens.Count > 2)
        {
            string opAndValue = tokens[2];
            ParseOperatorAndValue(opAndValue, entry);
        }

        // Parse message (everything after operator/value, join all remaining tokens)
        if(tokens.Count > 3) entry.MessageTemplate = AppendTrailingWhitespace(line, string.Join(" ", tokens.Skip(3)));

        return entry;
    }

    // libmagic's message field runs to the end of the line, including any
    // trailing whitespace (e.g. "\b with " in msdos's icon-resource rule, used
    // to produce "with  PNG image data" - the extra space comes from this
    // trailing space plus the auto-inserted separator before the next message).
    // The tokenizer drops trailing whitespace since it doesn't form a token, so
    // re-attach it here from the original line.
    private static string AppendTrailingWhitespace(string line, string messageTemplate)
    {
        int end = line.Length;

        while(end > 0 && (line[end - 1] == ' ' || line[end - 1] == '\t')) end--;

        if(end < line.Length) messageTemplate += line[end..];

        return messageTemplate;
    }

    private static List<string> TokenizeLine(string line, int startIdx)
    {
        var tokens  = new List<string>();
        var current = new StringBuilder();
        var inQuote = false;
        int i       = startIdx;

        while(i < line.Length)
        {
            char ch = line[i];

            if(ch == '"')
            {
                // A quote starts a quoted token only when it's the first character
                // of the token (e.g. message field "DSD %u"); a quote that appears
                // mid-token (e.g. the value \<?xml\ version=") is just a literal
                // character. A quote seen while already in a quoted token always
                // closes it.
                if(inQuote)
                    inQuote                          = false;
                else if(current.Length == 0) inQuote = true;

                current.Append(ch);
                i++;

                continue;
            }

            // Escaped character (for values like GNU\ tar-)
            if(ch == '\\' && i + 1 < line.Length && !inQuote)
            {
                current.Append(ch);
                current.Append(line[i + 1]);
                i += 2;

                continue;
            }

            if(!inQuote && (ch == '\t' || ch == ' '))
            {
                if(current.Length > 0)
                {
                    tokens.Add(current.ToString());
                    current.Clear();
                }

                i++;

                continue;
            }

            current.Append(ch);
            i++;
        }

        if(current.Length > 0) tokens.Add(current.ToString());

        return tokens;
    }

    private static MagicOffset ParseOffset(string offsetStr, bool isRelative)
    {
        if(isRelative)
        {
            // "&(...)" - an indirect offset whose resolved value is added to where
            // the previous match in this chain finished.
            if(offsetStr.StartsWith("(", StringComparison.Ordinal) && offsetStr.EndsWith(")", StringComparison.Ordinal))
                return ParseIndirectOffset(offsetStr) with
                {
                    Kind = MagicOffsetKind.RelativeIndirect
                };

            return new MagicOffset(MagicOffsetKind.RelativeToPreviousMatch, ParseNumeric(offsetStr));
        }

        // Check for indirect offset (x.l), (x.s), etc.
        if(offsetStr.StartsWith("(", StringComparison.Ordinal) && offsetStr.EndsWith(")", StringComparison.Ordinal))
            return ParseIndirectOffset(offsetStr);

        // Simple absolute offset
        return new MagicOffset(MagicOffsetKind.Absolute, ParseNumeric(offsetStr));
    }

    private static MagicOffset ParseIndirectOffset(string spec)
    {
        // Format: (offset.sizechar[+-adj]), where offset may have a leading '&'
        // meaning "relative to where the previous match in this chain finished"
        // (the pointer is read from parentEoffset + offset rather than base + offset).
        string   inner = spec[1..^1]; // Remove ( )
        string[] parts = inner.Split('.');

        string baseOffsetStr      = parts[0];
        bool   pointerPosRelative = baseOffsetStr.StartsWith("&", StringComparison.Ordinal);

        if(pointerPosRelative) baseOffsetStr = baseOffsetStr[1..];

        long baseOffset = ParseNumeric(baseOffsetStr);

        // No ".sizechar" given (e.g. "(&-4)", "(&0)") - libmagic defaults to a
        // 4-byte little-endian (native) long.
        if(parts.Length < 2)
        {
            return new MagicOffset(MagicOffsetKind.Indirect, baseOffset)
            {
                IndirectSizeChar                = 'l',
                IndirectEndian                  = MagicEndian.Little,
                IndirectPointerPositionRelative = pointerPosRelative
            };
        }

        string rest = parts[1];

        char sizeChar   = rest[0];
        var  adjustment = 0L;
        var  op         = '+';

        // Parse [+-*/%&|^]adjustment - a single operator character followed by the
        // operand, applied to the value read from the indirect pointer location
        // (e.g. "(8.s*16)" reads a short at offset 8 and multiplies it by 16).
        if(rest.Length > 1)
        {
            string adjStr = rest[1..];

            if(adjStr[0] is '+' or '-' or '*' or '/' or '%' or '&' or '|' or '^')
            {
                op         = adjStr[0];
                adjustment = ParseNumeric(adjStr[1..]);
            }
            else
                adjustment = ParseNumeric(adjStr);
        }

        // Lowercase letters = little-endian, uppercase = big-endian, m/M = middle-endian (PDP-11)
        MagicEndian endian = char.ToLower(sizeChar) == 'm'
                                 ? MagicEndian.Me
                                 : char.IsUpper(sizeChar)
                                     ? MagicEndian.Big
                                     : MagicEndian.Little;

        return new MagicOffset(MagicOffsetKind.Indirect, baseOffset)
        {
            IndirectSizeChar                = char.ToLower(sizeChar),
            IndirectEndian                  = endian,
            IndirectAdjustment              = adjustment,
            IndirectOperator                = op,
            IndirectPointerPositionRelative = pointerPosRelative
        };
    }

    private static MagicType ParseType(string typeStr)
    {
        string original = typeStr;
        ulong? mask     = ParseMask(ref typeStr);

        // Check for name/use/default/clear keywords
        if(typeStr.Equals("name", StringComparison.Ordinal)) return new MagicType(MagicTypeKind.Name, Mask: mask);

        if(typeStr.Equals("use", StringComparison.Ordinal)) return new MagicType(MagicTypeKind.Use, Mask: mask);

        if(typeStr.Equals("default", StringComparison.Ordinal)) return new MagicType(MagicTypeKind.Default, Mask: mask);

        if(typeStr.Equals("clear", StringComparison.Ordinal)) return new MagicType(MagicTypeKind.Clear, Mask: mask);

        // Check for unsigned prefix
        bool unsigned        = typeStr.StartsWith("u", StringComparison.Ordinal);
        if(unsigned) typeStr = typeStr[1..];

        // Determine endianness
        MagicEndian endian = MagicEndian.Native;

        if(typeStr.StartsWith("be", StringComparison.Ordinal))
        {
            endian  = MagicEndian.Big;
            typeStr = typeStr[2..];
        }
        else if(typeStr.StartsWith("le", StringComparison.Ordinal))
        {
            endian  = MagicEndian.Little;
            typeStr = typeStr[2..];
        }
        else if(typeStr.StartsWith("me", StringComparison.Ordinal))
        {
            endian  = MagicEndian.Me;
            typeStr = typeStr[2..];
        }

        // Parse base type and flags
        (MagicTypeKind kind, TypeParseFlags flags) = ParseTypeKindAndFlags(typeStr);

        return new MagicType(kind,
                             unsigned,
                             endian,
                             mask,
                             flags.StringFlags,
                             flags.SearchRange,
                             flags.PstringLengthKind,
                             flags.RegexFlags,
                             flags.NumericDivisor,
                             flags.NumericModulo,
                             flags.TypeAdjustment);
    }

    private static (MagicTypeKind, TypeParseFlags) ParseTypeKindAndFlags(string typeStr)
    {
        // Handle types with flags: string/c, search/1024, pstring/H, regex/c, string16/...
        var   flags      = new TypeParseFlags();
        long? modulo     = null;
        long  adjustment = 0;

        // Numeric modulo suffix: TYPE%N (e.g. ubyte%10)
        int pctIdx = typeStr.IndexOf('%');

        if(pctIdx > 0 && TryParseNumeric(typeStr[(pctIdx + 1)..], out long modVal))
        {
            modulo  = modVal;
            typeStr = typeStr[..pctIdx];
        }

        // Type-level offset adjustment: TYPE+N or TYPE-N (e.g. byte+2)
        // Look for + or - that's not at the start (to distinguish from negative numbers)
        int plusIdx  = typeStr.LastIndexOf('+');
        int minusIdx = typeStr.LastIndexOf('-');
        int adjIdx   = -1;

        if(plusIdx > 0 && TryParseNumeric(typeStr[(plusIdx + 1)..], out long adjVal))
        {
            adjustment = adjVal;
            typeStr    = typeStr[..plusIdx];
            adjIdx     = plusIdx;
        }
        else if(minusIdx > 0 && TryParseNumeric(typeStr[(minusIdx + 1)..], out long negAdjVal))
        {
            adjustment = -negAdjVal;
            typeStr    = typeStr[..minusIdx];
            adjIdx     = minusIdx;
        }

        int    slashIdx = typeStr.IndexOf('/');
        string baseType;
        var    flagsStr = "";

        if(slashIdx > 0)
        {
            baseType = typeStr[..slashIdx];
            flagsStr = typeStr[(slashIdx + 1)..];
        }
        else
            baseType = typeStr;

        MagicTypeKind kind = baseType switch
                             {
                                 "byte"       => MagicTypeKind.Byte,
                                 "short"      => MagicTypeKind.Short,
                                 "long"       => MagicTypeKind.Long,
                                 "quad"       => MagicTypeKind.Quad,
                                 "float"      => MagicTypeKind.Float,
                                 "double"     => MagicTypeKind.Double,
                                 "string"     => MagicTypeKind.String,
                                 "pstring"    => MagicTypeKind.PString,
                                 "string16"   => MagicTypeKind.String16,
                                 "bestring16" => MagicTypeKind.String16,
                                 "lestring16" => MagicTypeKind.String16,
                                 "search"     => MagicTypeKind.Search,
                                 "regex"      => MagicTypeKind.Regex,
                                 "date"       => MagicTypeKind.Date,
                                 "ldate"      => MagicTypeKind.LDate,
                                 "qdate"      => MagicTypeKind.QDate,
                                 "qldate"     => MagicTypeKind.QLDate,
                                 "qwdate"     => MagicTypeKind.QWDate,
                                 "msdosdate"  => MagicTypeKind.MsDosDate,
                                 "msdostime"  => MagicTypeKind.MsDosTime,
                                 "guid"       => MagicTypeKind.Guid,
                                 "der"        => MagicTypeKind.Der,
                                 "indirect"   => MagicTypeKind.Indirect,
                                 "offset"     => MagicTypeKind.Offset,
                                 _            => MagicTypeKind.Unknown
                             };

        bool isNumeric = kind is MagicTypeKind.Byte
                              or MagicTypeKind.Short
                              or MagicTypeKind.Long
                              or MagicTypeKind.Quad
                              or MagicTypeKind.Date
                              or MagicTypeKind.LDate
                              or MagicTypeKind.QDate
                              or MagicTypeKind.QLDate
                              or MagicTypeKind.QWDate
                              or MagicTypeKind.MsDosDate
                              or MagicTypeKind.MsDosTime
                              or MagicTypeKind.Float
                              or MagicTypeKind.Double
                              or MagicTypeKind.Offset;

        // Parse flags if present
        if(!string.IsNullOrEmpty(flagsStr))
        {
            // Numeric divisor suffix: TYPE/N (e.g. ubyte/10)
            if(isNumeric && long.TryParse(flagsStr, out long divVal))
            {
                flags = flags with
                {
                    NumericDivisor = divVal
                };
            }
            else
                flags = ParseTypeFlags(kind, flagsStr);
        }

        if(modulo.HasValue)
        {
            flags = flags with
            {
                NumericModulo = modulo
            };
        }

        flags = flags with
        {
            TypeAdjustment = adjustment
        };

        return (kind, flags);
    }

    private static TypeParseFlags ParseTypeFlags(MagicTypeKind kind, string flagsStr)
    {
        StringFlags stringFlags       = StringFlags.None;
        int?        searchRange       = null;
        var         pstringLengthKind = 'b';
        string?     regexFlags        = null;

        // TYPE/N/flags (e.g. "search/0x2b4/sb"): split off the leading numeric
        // range before processing the remaining flag characters - otherwise the
        // '/' and trailing flag letters get swallowed into a failed numeric parse
        // and the flags (case-insensitive, compact-blank, etc.) are silently lost.
        if(kind is MagicTypeKind.Search or MagicTypeKind.String or MagicTypeKind.String16 or MagicTypeKind.PString)
        {
            int rangeSlashIdx = flagsStr.IndexOf('/');

            if(rangeSlashIdx > 0 && TryParseNumeric(flagsStr[..rangeSlashIdx], out long range))
            {
                searchRange = (int)range;
                flagsStr    = flagsStr[(rangeSlashIdx + 1)..];
            }
        }

        foreach(char flag in flagsStr)
        {
            switch(flag)
            {
                case 'c':
                    stringFlags |= StringFlags.CaseInsensitive;

                    break;
                case 'b':
                    stringFlags |= StringFlags.CompactBlank;

                    break;
                case 'B':
                    stringFlags |= StringFlags.CompactOptionalBlank;

                    break;
                case 'T':
                    stringFlags |= StringFlags.TrimSpaces;

                    break;
                case 'H':
                    pstringLengthKind = 'H';

                    break;
                case 'L':
                    pstringLengthKind = 'L';

                    break;
                case 'J':
                    pstringLengthKind = 'J';

                    break;
                case 's':
                    regexFlags = (regexFlags ?? "") + "s";

                    break;
                case 'l':
                    regexFlags = (regexFlags ?? "") + "l";

                    break;
                case 'W':
                    regexFlags = (regexFlags ?? "") + "W";

                    break;
                case 't':
                    regexFlags = (regexFlags ?? "") + "t";

                    break;
                default:
                    // Could be a numeric range: search/N (scan window) or string/N,
                    // string16/N, pstring/N (str_range - max bytes extracted for %s
                    // when there's no comparison pattern, e.g. "string/4 x ... %s ...")
                    if(char.IsDigit(flag) &&
                       kind is MagicTypeKind.Search
                            or MagicTypeKind.String
                            or MagicTypeKind.String16
                            or MagicTypeKind.PString)
                    {
                        // Parse numeric range (decimal, hex "0x..." or octal "0...")
                        if(TryParseNumeric(flagsStr, out long range)) searchRange = (int)range;

                        return new TypeParseFlags(stringFlags, searchRange, pstringLengthKind, regexFlags);
                    }

                    break;
            }
        }

        return new TypeParseFlags(stringFlags, searchRange, pstringLengthKind, regexFlags);
    }

    private static ulong? ParseMask(ref string typeStr)
    {
        int ampIdx = typeStr.IndexOf('&');

        if(ampIdx < 0) return null;

        string maskStr = typeStr[(ampIdx + 1)..];
        typeStr = typeStr[..ampIdx];

        return ParseUnsignedNumeric(maskStr);
    }

    private static void ParseOperatorAndValue(string opAndValue, MagicEntry entry)
    {
        if(string.IsNullOrEmpty(opAndValue)) return;

        // Check for x (always true)
        if(opAndValue == "x")
        {
            entry.Operator         = MagicOperator.Always;
            entry.OperatorRawValue = null;

            return;
        }

        // Parse operator at start (if present)
        char   op       = opAndValue[0];
        string valueStr = opAndValue;

        // Check if first character is an operator.
        // Note: 'x' is intentionally NOT treated as an operator prefix here - the
        // standalone "x" (always-match) token is already handled above. A value that
        // merely starts with the letter 'x' (e.g. "xMovieSetter") is a literal string.
        if(op == '=' || op == '!' || op == '<' || op == '>' || op == '&' || op == '^')
        {
            valueStr = opAndValue[1..];

            entry.Operator = op switch
                             {
                                 '=' => MagicOperator.Equal,
                                 '!' => MagicOperator.NotEqual,
                                 '<' => MagicOperator.Less,
                                 '>' => MagicOperator.Greater,
                                 '&' => MagicOperator.AndAllBits,
                                 '^' => MagicOperator.XorAnyBits,
                                 _   => MagicOperator.Equal
                             };

            entry.OperatorRawValue = valueStr;
        }
        else
        {
            // No explicit operator, entire opAndValue is the value
            entry.Operator = MagicOperator.Equal;
            valueStr       = opAndValue;
        }

        // Parse the value based on type
        ParseComparisonValue(entry, valueStr);
    }

    private static void ParseComparisonValue(MagicEntry entry, string valueStr)
    {
        try
        {
            switch(entry.Type.Kind)
            {
                case MagicTypeKind.String:
                case MagicTypeKind.Search:
                case MagicTypeKind.String16:
                    entry.ComparisonBytes = DecodeStringLiteral(valueStr);

                    break;

                case MagicTypeKind.PString:
                    entry.ComparisonBytes = DecodeStringLiteral(valueStr);

                    // Relational operators on pstring compare the length-prefix value numerically.
                    if(entry.Operator is MagicOperator.Greater or MagicOperator.Less)
                        entry.ComparisonNumeric = ParseNumeric(valueStr);

                    break;

                case MagicTypeKind.Regex:
                    // Decode C-style escapes (e.g. \^ -> ^, \. -> ., \\ -> \) so the
                    // resulting pattern matches libmagic's regex semantics.
                    byte[] decodedRegexBytes = DecodeStringLiteral(valueStr);
                    entry.RegexPattern    = Encoding.Latin1.GetString(decodedRegexBytes);
                    entry.ComparisonBytes = decodedRegexBytes;

                    break;

                case MagicTypeKind.Guid:
                    entry.ComparisonBytes = ParseGuid(valueStr);

                    break;

                case MagicTypeKind.Der:
                    // DER values are parsed at evaluation time
                    // Store the raw spec
                    break;

                case MagicTypeKind.Byte:
                case MagicTypeKind.Short:
                case MagicTypeKind.Long:
                case MagicTypeKind.Quad:
                case MagicTypeKind.Date:
                case MagicTypeKind.LDate:
                case MagicTypeKind.QDate:
                case MagicTypeKind.QLDate:
                case MagicTypeKind.QWDate:
                case MagicTypeKind.MsDosDate:
                case MagicTypeKind.MsDosTime:
                case MagicTypeKind.Offset:
                    long numericValue = ParseNumeric(valueStr);

                    // Match libmagic's file_signextend: for signed types, the parsed literal
                    // is sign-extended to the type's width so it compares equal to a
                    // sign-extended file value (e.g. "byte 0xcf" must equal a file byte
                    // 0xCF read as the signed value -49).
                    if(!entry.Type.Unsigned)
                    {
                        numericValue = entry.Type.Kind switch
                                       {
                                           MagicTypeKind.Byte  => (sbyte)numericValue,
                                           MagicTypeKind.Short => (short)numericValue,
                                           MagicTypeKind.Long
                                            or MagicTypeKind.Date
                                            or MagicTypeKind.LDate
                                            or MagicTypeKind.MsDosDate
                                            or MagicTypeKind.MsDosTime => (int)numericValue,
                                           _ => numericValue
                                       };
                    }

                    entry.ComparisonNumeric = numericValue;

                    break;

                case MagicTypeKind.Float:
                case MagicTypeKind.Double:
                    if(double.TryParse(valueStr, out double floatValue)) entry.ComparisonFloat = floatValue;

                    break;
            }
        }
        catch
        {
            // Silently skip parsing errors
        }
    }

    private static byte[] DecodeStringLiteral(string str)
    {
        var result = new List<byte>();
        var i      = 0;

        while(i < str.Length)
        {
            if(str[i] == '\\' && i + 1 < str.Length)
            {
                char nextChar = str[i + 1];

                switch(nextChar)
                {
                    case 'n':
                        result.Add((byte)'\n');
                        i += 2;

                        break;
                    case 't':
                        result.Add((byte)'\t');
                        i += 2;

                        break;
                    case 'r':
                        result.Add((byte)'\r');
                        i += 2;

                        break;
                    case 'f':
                        result.Add((byte)'\f');
                        i += 2;

                        break;
                    case 'b':
                        result.Add((byte)'\b');
                        i += 2;

                        break;
                    case 'a':
                        result.Add((byte)'\a');
                        i += 2;

                        break;
                    case 'v':
                        result.Add((byte)'\v');
                        i += 2;

                        break;
                    case '\\':
                        result.Add((byte)'\\');
                        i += 2;

                        break;
                    case ' ':
                        result.Add((byte)' ');
                        i += 2;

                        break;
                    case 'x':
                        if(i + 3 < str.Length && IsHexDigit(str[i + 2]) && IsHexDigit(str[i + 3]))
                        {
                            string hexStr = str.Substring(i + 2, 2);

                            if(byte.TryParse(hexStr, NumberStyles.HexNumber, null, out byte hexByte))
                            {
                                result.Add(hexByte);
                                i += 4;
                            }
                            else
                            {
                                result.Add((byte)str[i]);
                                i++;
                            }
                        }
                        else
                        {
                            result.Add((byte)str[i]);
                            i++;
                        }

                        break;
                    default:
                        // Octal: \DDD
                        if(char.IsDigit(nextChar))
                        {
                            var octStr = nextChar.ToString();
                            int j      = i + 2;

                            while(j < str.Length && j < i + 4 && char.IsDigit(str[j]) && str[j] < '8')
                            {
                                octStr += str[j];
                                j++;
                            }

                            try
                            {
                                var octValue = Convert.ToInt32(octStr, 8);

                                if(octValue <= 255)
                                {
                                    result.Add((byte)octValue);
                                    i = j;

                                    break;
                                }
                            }
                            catch
                            {
                                // Fall through to default handling
                            }
                        }

                        // Not recognized: in magic file format, backslash escapes any character
                        // (e.g. \^ is a literal caret). Skip the backslash, use the character.
                        result.Add((byte)nextChar);
                        i += 2;

                        break;
                }
            }
            else
            {
                result.Add((byte)str[i]);
                i++;
            }
        }

        return result.ToArray();
    }

    private static bool IsHexDigit(char c) => char.IsDigit(c) || c >= 'a' && c <= 'f' || c >= 'A' && c <= 'F';

    private static byte[] ParseGuid(string guidStr)
    {
        // Parse XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX format
        try
        {
            var guid = Guid.Parse(guidStr);

            return guid.ToByteArray();
        }
        catch
        {
            return Array.Empty<byte>();
        }
    }

    private static void ParseAnnotation(string annotationLine, MagicEntry entry)
    {
        // Annotation lines are "!:key<whitespace>value" - magic files separate the
        // key from its value with a tab, not a space, so split on either.
        int wsIdx = annotationLine.IndexOfAny([' ', '\t']);

        if(wsIdx < 0) return;

        string key   = annotationLine[..wsIdx];
        string value = annotationLine[(wsIdx + 1)..].Trim(' ', '\t');

        switch(key)
        {
            case "!:mime":
                entry.MimeType = value;

                break;

            case "!:ext":
                entry.Extensions = value.Split('/').ToList();

                break;

            case "!:strength":
                if(value.Length > 0)
                {
                    char op                                                      = value[0];
                    if(int.TryParse(value[1..], out int operand)) entry.Strength = new MagicStrength(op, operand);
                }

                break;
        }
    }

    /// <summary>
    ///     Like <see cref="ParseNumeric" /> but returns false instead of throwing for
    ///     non-numeric input (e.g. when probing whether a "TYPE%X"/"TYPE+X" suffix is
    ///     actually a numeric modulo/adjustment). Accepts the same hex/octal/decimal
    ///     forms (e.g. "0x10").
    /// </summary>
    private static bool TryParseNumeric(string str, out long value)
    {
        try
        {
            value = ParseNumeric(str);

            return true;
        }
        catch
        {
            value = 0;

            return false;
        }
    }

    private static long ParseNumeric(string str)
    {
        str = str.Trim();

        // Indirect-offset adjustments are sometimes wrapped in parentheses, e.g.
        // "(&0x0f.l+(-4))" has an inner adjustment of "(-4)".
        if(str.StartsWith("(", StringComparison.Ordinal) && str.EndsWith(")", StringComparison.Ordinal))
            str = str[1..^1].Trim();

        // Indirect-offset adjustments are often written with an explicit sign,
        // e.g. "(0x3c.l+0x02)" or "(0x3c.l-0x02)". Strip the sign here so the
        // hex/octal/decimal detection below applies to the remaining digits.
        bool negative = str.StartsWith("-");

        if(negative || str.StartsWith("+")) str = str[1..];

        long value;

        if(str.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            value = long.Parse(str[2..], NumberStyles.HexNumber);
        else if(str.StartsWith("0") && str.Length > 1)
            value = Convert.ToInt64(str, 8); // Octal
        else
            value = long.Parse(str);

        return negative ? -value : value;
    }

    private static ulong ParseUnsignedNumeric(string str)
    {
        str = str.Trim();

        // Handle ~ complement
        var complement = false;

        if(str.StartsWith("~", StringComparison.Ordinal))
        {
            complement = true;
            str        = str[1..];
        }

        ulong value;

        if(str.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            value = ulong.Parse(str[2..], NumberStyles.HexNumber);
        else if(str.StartsWith("0") && str.Length > 1)
            value = Convert.ToUInt64(str, 8); // Octal
        else
            value = ulong.Parse(str);

        return complement ? ~value : value;
    }

    private sealed record TypeParseFlags
    (
        StringFlags StringFlags       = StringFlags.None,
        int?        SearchRange       = null,
        char        PstringLengthKind = 'b',
        string?     RegexFlags        = null,
        long?       NumericDivisor    = null,
        long?       NumericModulo     = null,
        long        TypeAdjustment    = 0
    );
}