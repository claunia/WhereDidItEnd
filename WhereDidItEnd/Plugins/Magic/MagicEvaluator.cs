using System.Text;
using System.Text.RegularExpressions;

namespace WhereDidItEnd.Plugins.Magic;

/// <summary>
///     Evaluates a parsed magic database against file bytes to identify file types.
///     Implements the actual libmagic evaluation algorithm with proper base-offset model.
/// </summary>
public sealed class MagicEvaluator
{
    private const    int           MaxRecursionDepth = 100;
    private readonly MagicDatabase _database;

    public MagicEvaluator(MagicDatabase database) => _database = database;

    public MagicMatchResult Evaluate(byte[] buffer, long fileLength)
    {
        var matches        = new List<(int strength, string description, string? mime, IReadOnlyList<string>? ext)>();
        var recursionDepth = 0;

        foreach(MagicEntry rule in _database.TopLevelRules)
        {
            MatchState? result = EvaluateChain(new[]
                                               {
                                                   rule
                                               },
                                               buffer,
                                               fileLength,
                                               0,
                                               ref recursionDepth,
                                               0);

            if(result != null) matches.Add((result.Strength, result.Description, result.MimeType, result.Extensions));
        }

        if(matches.Count == 0) return MagicMatchResult.NoMatch;

        // Sort by strength descending, then by order
        (int strength, string description, string? mime, IReadOnlyList<string>? ext) best =
            matches.OrderByDescending(m => m.strength).First();

        return new MagicMatchResult(true, best.description, best.mime, best.ext, best.strength);
    }

    private MatchState? EvaluateChain(MagicEntry[] entries,        byte[] buffer, long fileLength, long baseOffset,
                                      ref int      recursionDepth, long   parentEoffset)
    {
        if(recursionDepth > MaxRecursionDepth) return null;

        var         anySiblingMatched = false;
        MatchState? chainResult       = null;

        foreach(MagicEntry entry in entries)
        {
            // Handle special keywords
            if(entry.Type.Kind == MagicTypeKind.Default && anySiblingMatched)
            {
                // Skip default if a sibling already matched
                continue;
            }

            if(entry.Type.Kind == MagicTypeKind.Clear)
            {
                // Clear: reset sibling match flag but don't produce output
                anySiblingMatched = false;

                continue;
            }

            if(entry.Type.Kind == MagicTypeKind.Unknown)
            {
                // Skip unsupported types
                continue;
            }

            // Resolve offset
            long localOffset  = ResolveOffset(entry.Offset, parentEoffset);
            long actualOffset = localOffset + baseOffset;

            // Skip entries with out-of-bounds offsets
            if(actualOffset < 0 || actualOffset >= fileLength)
            {
                continue;
            }

            // Try to match this entry
            var state = new MatchState
            {
                Strength = MagicStrength.BaseStrength(entry)
            };

            var matched = false;

            switch(entry.Type.Kind)
            {
                case MagicTypeKind.Use:
                    if(entry.ResolvedUse != null)
                    {
                        recursionDepth++;

                        MatchState? useResult = EvaluateChain(entry.ResolvedUse.Children.ToArray(),
                                                              buffer,
                                                              fileLength,
                                                              actualOffset,
                                                              ref recursionDepth,
                                                              0);

                        recursionDepth--;

                        if(useResult != null)
                        {
                            state.Description =   useResult.Description;
                            state.MimeType    ??= useResult.MimeType;
                            state.Extensions  ??= useResult.Extensions;
                            state.Strength    +=  useResult.Strength;
                            matched           =   true;
                        }
                    }

                    break;

                case MagicTypeKind.Indirect:
                    // Read pointer value from file
                    if(TryReadIndirectPointer(entry, buffer, actualOffset, out long pointerValue))
                    {
                        recursionDepth++;

                        MatchState? indirectResult = EvaluateChain(_database.TopLevelRules.ToArray(),
                                                                   buffer,
                                                                   fileLength,
                                                                   pointerValue,
                                                                   ref recursionDepth,
                                                                   0);

                        recursionDepth--;

                        if(indirectResult != null)
                        {
                            state.Description =   indirectResult.Description;
                            state.MimeType    ??= indirectResult.MimeType;
                            state.Extensions  ??= indirectResult.Extensions;
                            state.Strength    +=  indirectResult.Strength;
                            matched           =   true;
                        }
                    }

                    break;

                case MagicTypeKind.Default:
                    // Default matches unconditionally
                    matched = true;

                    break;

                default:
                    // All other types: read and compare
                    if(TryMatchEntry(entry, buffer, fileLength, actualOffset, state)) matched = true;

                    break;
            }

            if(matched)
            {
                anySiblingMatched = true;

                // Update eoffset for children
                long eoffset = state.MatchOffset + state.MatchLength;

                // Evaluate children
                foreach(MagicEntry child in entry.Children)
                {
                    MatchState? childResult = EvaluateChain(new[]
                                                            {
                                                                child
                                                            },
                                                            buffer,
                                                            fileLength,
                                                            baseOffset,
                                                            ref recursionDepth,
                                                            eoffset);

                    if(childResult != null)
                    {
                        state.Description =   JoinMessages(state.Description, childResult.Description);
                        state.MimeType    ??= childResult.MimeType;
                        state.Extensions  ??= childResult.Extensions;
                        state.Strength    +=  childResult.Strength;
                    }
                }

                // First matching top-level rule wins
                if(chainResult == null)
                    chainResult                                            = state;
                else if(state.Strength > chainResult.Strength) chainResult = state;
            }
        }

        return chainResult;
    }

    private long ResolveOffset(MagicOffset offset, long parentEoffset)
    {
        return offset.Kind switch
               {
                   MagicOffsetKind.Absolute                => offset.Value,
                   MagicOffsetKind.RelativeToPreviousMatch => parentEoffset + offset.Value,
                   _                                       => 0
               };
    }

    private bool TryReadIndirectPointer(MagicEntry entry, byte[] buffer, long offset, out long pointerValue)
    {
        pointerValue = 0;

        // Indirect offsets are stored in OperatorRawValue or need special handling
        // For now, return false as indirect is complex and rarely used
        return false;
    }

    private bool TryMatchEntry(MagicEntry entry, byte[] buffer, long fileLength, long offset, MatchState state)
    {
        // Check bounds for fixed-size types
        int typeSize = entry.Type.SizeBytes;

        if(typeSize > 0 && offset + typeSize > fileLength) return false;

        state.MatchOffset = offset;

        // Dispatch based on type
        return entry.Type.Kind switch
               {
                   MagicTypeKind.Byte or MagicTypeKind.Short or MagicTypeKind.Long or MagicTypeKind.Quad =>
                       TryMatchNumeric(entry, buffer, offset, state),

                   MagicTypeKind.Float => TryMatchFloat(entry, buffer, offset, state),

                   MagicTypeKind.Double => TryMatchDouble(entry, buffer, offset, state),

                   MagicTypeKind.String => TryMatchString(entry, buffer, offset, state),

                   MagicTypeKind.Search => TryMatchSearch(entry, buffer, fileLength, offset, state),

                   MagicTypeKind.Regex => TryMatchRegex(entry, buffer, fileLength, offset, state),

                   MagicTypeKind.PString => TryMatchPstring(entry, buffer, fileLength, offset, state),

                   MagicTypeKind.String16 => TryMatchString16(entry, buffer, offset, state),

                   MagicTypeKind.Date
                    or MagicTypeKind.LDate
                    or MagicTypeKind.QDate
                    or MagicTypeKind.QLDate
                    or MagicTypeKind.QWDate => TryMatchDate(entry, buffer, offset, state),

                   MagicTypeKind.MsDosDate or MagicTypeKind.MsDosTime => TryMatchMsDosDateTime(entry,
                       buffer,
                       offset,
                       state),

                   MagicTypeKind.Guid => TryMatchGuid(entry, buffer, offset, state),

                   MagicTypeKind.Der => TryMatchDer(entry, buffer, fileLength, offset, state),

                   _ => false
               };
    }

    private bool TryMatchNumeric(MagicEntry entry, byte[] buffer, long offset, MatchState state)
    {
        int sizeBytes = entry.Type.SizeBytes;

        if(offset + sizeBytes > buffer.Length) return false;

        // Read bytes
        byte[] bytes = buffer[(int)offset..(int)(offset + sizeBytes)];

        // Apply endianness
        if(entry.Type.Endian == MagicEndian.Big && BitConverter.IsLittleEndian)
            bytes                                          = bytes.Reverse().ToArray();
        else if(entry.Type.Endian == MagicEndian.Me) bytes = ApplyMiddleEndian(bytes);

        // Read as typed value
        long value = entry.Type.Kind switch
                     {
                         MagicTypeKind.Byte => entry.Type.Unsigned ? bytes[0] : (sbyte)bytes[0],
                         MagicTypeKind.Short => entry.Type.Unsigned
                                                    ? BitConverter.ToUInt16(bytes, 0)
                                                    : BitConverter.ToInt16(bytes, 0),
                         MagicTypeKind.Long => entry.Type.Unsigned
                                                   ? BitConverter.ToUInt32(bytes, 0)
                                                   : BitConverter.ToInt32(bytes, 0),
                         MagicTypeKind.Quad => entry.Type.Unsigned
                                                   ? (long)BitConverter.ToUInt64(bytes, 0)
                                                   : BitConverter.ToInt64(bytes, 0),
                         _ => 0
                     };

        // Apply mask
        if(entry.Type.Mask.HasValue) value = (long)((ulong)value & entry.Type.Mask.Value);

        state.MatchLength = sizeBytes;

        // Compare
        if(entry.Operator == MagicOperator.Always)
        {
            state.Description = FormatMessage(entry.MessageTemplate, value);
            if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
            if(entry.Extensions != null) state.Extensions = entry.Extensions;

            return true;
        }

        if(entry.ComparisonNumeric == null) return false;

        long compareValue = entry.ComparisonNumeric.Value;

        bool matches = entry.Operator switch
                       {
                           MagicOperator.Equal      => value                  == compareValue,
                           MagicOperator.NotEqual   => value                  != compareValue,
                           MagicOperator.Less       => value                  < compareValue,
                           MagicOperator.Greater    => value                  > compareValue,
                           MagicOperator.AndAllBits => (value & compareValue) == compareValue,
                           MagicOperator.XorAnyBits => (value ^ compareValue) != 0,
                           _                        => false
                       };

        if(matches)
        {
            state.Description = FormatMessage(entry.MessageTemplate, value);
            if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
            if(entry.Extensions != null) state.Extensions = entry.Extensions;
        }

        return matches;
    }

    private bool TryMatchFloat(MagicEntry entry, byte[] buffer, long offset, MatchState state)
    {
        if(offset + 4 > buffer.Length) return false;

        byte[] bytes = buffer[(int)offset..(int)(offset + 4)];

        if(entry.Type.Endian == MagicEndian.Big && BitConverter.IsLittleEndian) bytes = bytes.Reverse().ToArray();

        var value = BitConverter.ToSingle(bytes, 0);
        state.MatchLength = 4;

        if(entry.Operator == MagicOperator.Always)
        {
            state.Description = FormatMessage(entry.MessageTemplate, (double)value);
            if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
            if(entry.Extensions != null) state.Extensions = entry.Extensions;

            return true;
        }

        if(entry.ComparisonFloat == null) return false;

        bool matches = entry.Operator switch
                       {
                           MagicOperator.Equal    => value == entry.ComparisonFloat.Value,
                           MagicOperator.NotEqual => value != entry.ComparisonFloat.Value,
                           MagicOperator.Less     => value < entry.ComparisonFloat.Value,
                           MagicOperator.Greater  => value > entry.ComparisonFloat.Value,
                           _                      => false
                       };

        if(matches)
        {
            state.Description = FormatMessage(entry.MessageTemplate, (double)value);
            if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
            if(entry.Extensions != null) state.Extensions = entry.Extensions;
        }

        return matches;
    }

    private bool TryMatchDouble(MagicEntry entry, byte[] buffer, long offset, MatchState state)
    {
        if(offset + 8 > buffer.Length) return false;

        byte[] bytes = buffer[(int)offset..(int)(offset + 8)];

        if(entry.Type.Endian == MagicEndian.Big && BitConverter.IsLittleEndian) bytes = bytes.Reverse().ToArray();

        var value = BitConverter.ToDouble(bytes, 0);
        state.MatchLength = 8;

        if(entry.Operator == MagicOperator.Always)
        {
            state.Description = FormatMessage(entry.MessageTemplate, value);
            if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
            if(entry.Extensions != null) state.Extensions = entry.Extensions;

            return true;
        }

        if(entry.ComparisonFloat == null) return false;

        bool matches = entry.Operator switch
                       {
                           MagicOperator.Equal    => value == entry.ComparisonFloat.Value,
                           MagicOperator.NotEqual => value != entry.ComparisonFloat.Value,
                           MagicOperator.Less     => value < entry.ComparisonFloat.Value,
                           MagicOperator.Greater  => value > entry.ComparisonFloat.Value,
                           _                      => false
                       };

        if(matches)
        {
            state.Description = FormatMessage(entry.MessageTemplate, value);
            if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
            if(entry.Extensions != null) state.Extensions = entry.Extensions;
        }

        return matches;
    }

    private bool TryMatchString(MagicEntry entry, byte[] buffer, long offset, MatchState state)
    {
        if(entry.ComparisonBytes == null || entry.ComparisonBytes.Length == 0) return false;

        if(offset + entry.ComparisonBytes.Length > buffer.Length) return false;

        byte[] pattern   = entry.ComparisonBytes;
        byte[] fileBytes = buffer[(int)offset..(int)(offset + pattern.Length)];

        bool matches = BytesEqual(fileBytes, pattern, entry.Type.StringFlags);
        state.MatchLength = pattern.Length;

        if(entry.Operator == MagicOperator.Equal && !matches) return false;

        if(entry.Operator == MagicOperator.NotEqual && matches) return false;

        if(matches || entry.Operator == MagicOperator.Always)
        {
            string extractedStr = Encoding.Latin1.GetString(fileBytes);
            state.Description = FormatMessage(entry.MessageTemplate, extractedStr);
            if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
            if(entry.Extensions != null) state.Extensions = entry.Extensions;

            return true;
        }

        return false;
    }

    private bool TryMatchSearch(MagicEntry entry, byte[] buffer, long fileLength, long offset, MatchState state)
    {
        if(entry.ComparisonBytes == null || entry.ComparisonBytes.Length == 0) return false;

        byte[] pattern     = entry.ComparisonBytes;
        int    searchRange = entry.Type.SearchRange ?? (int)Math.Min(fileLength - offset, 4096);
        long   endPos      = Math.Min(offset + searchRange, fileLength - pattern.Length + 1);

        for(long i = offset; i < endPos; i++)
        {
            if(i + pattern.Length <= buffer.Length)
            {
                byte[] fileBytes = buffer[(int)i..(int)(i + pattern.Length)];

                if(BytesEqual(fileBytes, pattern, entry.Type.StringFlags))
                {
                    state.MatchLength = pattern.Length;
                    state.MatchOffset = i;
                    state.Description = FormatMessage(entry.MessageTemplate, "");
                    if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
                    if(entry.Extensions != null) state.Extensions = entry.Extensions;

                    return true;
                }
            }
        }

        return false;
    }

    private bool TryMatchRegex(MagicEntry entry, byte[] buffer, long fileLength, long offset, MatchState state)
    {
        if(entry.RegexPattern == null) return false;

        // Lazy-compile regex
        if(entry.CompiledRegex == null)
        {
            try
            {
                RegexOptions options = ParseRegexOptions(entry.Type.RegexFlags);
                entry.CompiledRegex = new Regex(entry.RegexPattern, options);
            }
            catch
            {
                return false;
            }
        }

        long   endPos      = Math.Min(offset + (entry.Type.SearchRange ?? 4096), fileLength);
        byte[] searchBytes = buffer[(int)offset..(int)endPos];
        string searchText  = Encoding.Latin1.GetString(searchBytes);

        Match match = entry.CompiledRegex.Match(searchText);

        if(match.Success)
        {
            state.MatchLength = match.Length;
            state.MatchOffset = offset + match.Index;

            string extractedStr = match.Groups.Count > 1 ? match.Groups[1].Value : match.Value;
            state.Description = FormatMessage(entry.MessageTemplate, extractedStr);
            if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
            if(entry.Extensions != null) state.Extensions = entry.Extensions;

            return true;
        }

        return false;
    }

    private bool TryMatchPstring(MagicEntry entry, byte[] buffer, long fileLength, long offset, MatchState state)
    {
        // Read length prefix
        int lengthSize = entry.Type.PstringLengthKind switch
                         {
                             'H' => 2,
                             'L' => 4,
                             'J' => 4,
                             _   => 1
                         };

        if(offset + lengthSize > buffer.Length) return false;

        long stringLength = entry.Type.PstringLengthKind switch
                            {
                                'b' => buffer[(int)offset],
                                'H' => BitConverter.ToUInt16(buffer, (int)offset),
                                'L' => BitConverter.ToUInt32(buffer, (int)offset),
                                'J' => BitConverter.ToUInt32(buffer, (int)offset),
                                _   => 0
                            };

        if(offset + lengthSize + stringLength > buffer.Length) return false;

        byte[] stringBytes  = buffer[(int)(offset + lengthSize)..(int)(offset + lengthSize + stringLength)];
        string extractedStr = Encoding.Latin1.GetString(stringBytes);

        state.MatchLength = lengthSize + (int)stringLength;
        state.Description = FormatMessage(entry.MessageTemplate, extractedStr);
        if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
        if(entry.Extensions != null) state.Extensions = entry.Extensions;

        return true;
    }

    private bool TryMatchString16(MagicEntry entry, byte[] buffer, long offset, MatchState state)
    {
        if(entry.ComparisonBytes == null || entry.ComparisonBytes.Length == 0) return false;

        // UTF-16 comparison
        if(offset + entry.ComparisonBytes.Length * 2 > buffer.Length) return false;

        Encoding encoding   = entry.Type.Endian == MagicEndian.Little ? Encoding.Unicode : Encoding.BigEndianUnicode;
        string   fileStr    = encoding.GetString(buffer, (int)offset, entry.ComparisonBytes.Length * 2);
        string   patternStr = Encoding.Latin1.GetString(entry.ComparisonBytes);

        bool matches = fileStr == patternStr;
        state.MatchLength = entry.ComparisonBytes.Length * 2;

        if(matches || entry.Operator == MagicOperator.Always)
        {
            state.Description = FormatMessage(entry.MessageTemplate, fileStr);
            if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
            if(entry.Extensions != null) state.Extensions = entry.Extensions;

            return true;
        }

        return false;
    }

    private bool TryMatchDate(MagicEntry entry, byte[] buffer, long offset, MatchState state)
    {
        int dateSize = entry.Type.Kind == MagicTypeKind.Quad   ||
                       entry.Type.Kind == MagicTypeKind.QLDate ||
                       entry.Type.Kind == MagicTypeKind.QWDate
                           ? 8
                           : 4;

        if(offset + dateSize > buffer.Length) return false;

        long epochSeconds = entry.Type.Kind switch
                            {
                                MagicTypeKind.Date   => BitConverter.ToInt32(buffer, (int)offset),
                                MagicTypeKind.LDate  => BitConverter.ToInt32(buffer, (int)offset),
                                MagicTypeKind.QDate  => BitConverter.ToInt64(buffer, (int)offset),
                                MagicTypeKind.QLDate => BitConverter.ToInt64(buffer, (int)offset),
                                MagicTypeKind.QWDate => BitConverter.ToInt32(buffer, (int)offset),
                                _                    => 0
                            };

        state.MatchLength = dateSize;

        try
        {
            DateTime dt      = DateTimeOffset.FromUnixTimeSeconds(epochSeconds).DateTime;
            string   dateStr = dt.ToString("ddd MMM  d HH:mm:ss yyyy").Replace("  ", " ");
            state.Description = FormatMessage(entry.MessageTemplate, dateStr);
        }
        catch
        {
            state.Description = FormatMessage(entry.MessageTemplate, epochSeconds.ToString());
        }

        if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
        if(entry.Extensions != null) state.Extensions = entry.Extensions;

        return true;
    }

    private bool TryMatchMsDosDateTime(MagicEntry entry, byte[] buffer, long offset, MatchState state)
    {
        if(offset + 2 > buffer.Length) return false;

        var value = BitConverter.ToUInt16(buffer, (int)offset);
        state.MatchLength = 2;

        string dateTimeStr;

        if(entry.Type.Kind == MagicTypeKind.MsDosDate)
        {
            int day   = value      & 0x1F;
            int month = value >> 5 & 0x0F;
            int year  = (value >> 9 & 0x7F) + 1980;
            dateTimeStr = $"{month:D2}/{day:D2}/{year}";
        }
        else
        {
            int second = (value & 0x1F) * 2;
            int minute = value >> 5  & 0x3F;
            int hour   = value >> 11 & 0x1F;
            dateTimeStr = $"{hour:D2}:{minute:D2}:{second:D2}";
        }

        state.Description = FormatMessage(entry.MessageTemplate, dateTimeStr);
        if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
        if(entry.Extensions != null) state.Extensions = entry.Extensions;

        return true;
    }

    private bool TryMatchGuid(MagicEntry entry, byte[] buffer, long offset, MatchState state)
    {
        if(entry.ComparisonBytes == null || entry.ComparisonBytes.Length != 16) return false;

        if(offset + 16 > buffer.Length) return false;

        byte[] fileBytes = buffer[(int)offset..(int)(offset + 16)];
        bool   matches   = fileBytes.SequenceEqual(entry.ComparisonBytes);

        state.MatchLength = 16;

        if(matches || entry.Operator == MagicOperator.Always)
        {
            var guid = new Guid(fileBytes);
            state.Description = FormatMessage(entry.MessageTemplate, guid.ToString());
            if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
            if(entry.Extensions != null) state.Extensions = entry.Extensions;

            return true;
        }

        return false;
    }

    private bool TryMatchDer(MagicEntry entry, byte[] buffer, long fileLength, long offset, MatchState state)
    {
        // Minimal DER matching - just recognize tag types
        if(offset >= buffer.Length) return false;

        byte tag = buffer[(int)offset];
        state.MatchLength = 1;

        // For now, return true for any DER match (simplified)
        state.Description = FormatMessage(entry.MessageTemplate, "");
        if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
        if(entry.Extensions != null) state.Extensions = entry.Extensions;

        return true;
    }

    private bool BytesEqual(byte[] a, byte[] b, StringFlags flags)
    {
        if(a.Length != b.Length) return false;

        if((flags & StringFlags.CaseInsensitive) == 0) return a.SequenceEqual(b);

        // Case-insensitive comparison (ASCII only)
        for(var i = 0; i < a.Length; i++)
        {
            var aChar = char.ToLowerInvariant((char)a[i]);
            var bChar = char.ToLowerInvariant((char)b[i]);

            if(aChar != bChar) return false;
        }

        return true;
    }

    private byte[] ApplyMiddleEndian(byte[] bytes)
    {
        // Middle-endian: byte swap pairs [1,0,3,2,...]
        if(bytes.Length < 2) return bytes;

        var result = new byte[bytes.Length];

        for(var i = 0; i < bytes.Length; i += 2)
        {
            result[i] = bytes[i + 1];
            result[i            + 1] = bytes[i];
        }

        return result;
    }

    private RegexOptions ParseRegexOptions(string? flags)
    {
        RegexOptions options = RegexOptions.None;

        if(flags == null) return options;

        foreach(char flag in flags)
        {
            switch(flag)
            {
                case 'c':
                    options |= RegexOptions.IgnoreCase;

                    break;
                case 's':
                    options |= RegexOptions.Singleline;

                    break;
                case 'm':
                    options |= RegexOptions.Multiline;

                    break;
                case 'x':
                    options |= RegexOptions.IgnorePatternWhitespace;

                    break;
            }
        }

        return options;
    }

    private string FormatMessage(string template, object? value)
    {
        if(string.IsNullOrEmpty(template)) return string.Empty;

        var result = new StringBuilder(template);

        if(value is long longValue)
        {
            ReplaceFormatSpecifier(result, "%d",   longValue.ToString());
            ReplaceFormatSpecifier(result, "%u",   ((ulong)longValue).ToString());
            ReplaceFormatSpecifier(result, "%x",   longValue.ToString("x"));
            ReplaceFormatSpecifier(result, "%X",   longValue.ToString("X"));
            ReplaceFormatSpecifier(result, "%o",   Convert.ToString(longValue, 8));
            ReplaceFormatSpecifier(result, "%ld",  longValue.ToString());
            ReplaceFormatSpecifier(result, "%lld", longValue.ToString());

            if(longValue >= 0 && longValue <= 127) ReplaceFormatSpecifier(result, "%c", ((char)longValue).ToString());
        }
        else if(value is double doubleValue)
        {
            ReplaceFormatSpecifier(result, "%d", ((long)doubleValue).ToString());
            ReplaceFormatSpecifier(result, "%f", doubleValue.ToString("F6"));
        }
        else if(value is string stringValue) ReplaceFormatSpecifier(result, "%s", stringValue);

        return result.ToString();
    }

    private void ReplaceFormatSpecifier(StringBuilder sb, string format, string replacement)
    {
        var idx = 0;

        while((idx = sb.ToString().IndexOf(format, idx)) >= 0)
        {
            sb.Remove(idx, format.Length);
            sb.Insert(idx, replacement);
            idx += replacement.Length;
        }
    }

    private string JoinMessages(string parent, string child)
    {
        if(string.IsNullOrEmpty(child)) return parent;

        if(string.IsNullOrEmpty(parent)) return child;

        // Handle \b (backspace — suppresses space)
        if(child.StartsWith("\\b", StringComparison.Ordinal)) return parent + child[2..];

        return parent + " " + child;
    }

    private sealed class MatchState
    {
        public string                 Description { get; set; } = string.Empty;
        public string?                MimeType    { get; set; }
        public IReadOnlyList<string>? Extensions  { get; set; }
        public int                    Strength    { get; set; }
        public long                   MatchOffset { get; set; } // Where in the file this match occurred
        public int                    MatchLength { get; set; } // How many bytes were consumed
    }
}