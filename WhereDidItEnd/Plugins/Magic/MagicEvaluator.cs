using System.Text;
using System.Text.RegularExpressions;

namespace WhereDidItEnd.Plugins.Magic;

/// <summary>
///     Evaluates a parsed magic database against file bytes to identify file types.
///     Implements the actual libmagic evaluation algorithm with proper base-offset model.
/// </summary>
public sealed class MagicEvaluator
{
    private const int MaxRecursionDepth = 100;

    // Matches printf-style integer conversions, e.g. %d, %02u, %#8.8x, %ld, %lld, %c.
    private static readonly Regex NumericFormatRegex =
        new(@"%([-+ 0#]*)(\d*)(?:\.(\d+))?(hh|h|ll|l|L|q|j|z|t)?([dioxXuc])", RegexOptions.Compiled);

    // Matches printf-style string conversions, e.g. %s, %-10s, %.5s, %-10.5s
    private static readonly Regex StringFormatRegex =
        new(@"%(?:[-+ 0#]*)(\d*)(?:\.(\d+))?(?:hh|h|ll|l|L|q|j|z|t)?s", RegexOptions.Compiled);

    private readonly MagicDatabase _database;

    public MagicEvaluator(MagicDatabase database) => _database = database;

    /// <summary>
    ///     Convenience overload for callers (and tests) that already have the
    ///     whole file in memory.
    /// </summary>
    public MagicMatchResult Evaluate(byte[] buffer, long fileLength) => Evaluate(new MemoryStream(buffer));

    /// <summary>
    ///     Evaluates the magic database against <paramref name="stream" />. The stream
    ///     must be seekable: magic rules can reference offsets anywhere in the file
    ///     (absolute offsets past any fixed prefix, negative offsets from EOF, and
    ///     indirect offsets that point anywhere), so the evaluator reads from the
    ///     stream at whatever position it needs, on demand - like libmagic's
    ///     pread()-based access.
    /// </summary>
    public MagicMatchResult Evaluate(Stream stream)
    {
        var matches        = new List<(int strength, string description, string? mime, IReadOnlyList<string>? ext)>();
        var recursionDepth = 0;

        foreach(MagicEntry rule in _database.TopLevelRules)
        {
            MatchState? result = EvaluateChain(new[]
                                               {
                                                   rule
                                               },
                                               stream,
                                               0,
                                               ref recursionDepth,
                                               0);

            // Top-level rule selection mirrors libmagic's apprentice_sort: competing
            // top-level entries are ordered by their own apprentice_magic_strength_1
            // (+ !:strength on that entry itself), not by a chain-wide sum - summing
            // in matched descendants' strengths caused several "DOS/MBR boot sector"
            // chains to lose to unrelated higher-strength chains (Memtest86/Lepton).
            if(result != null)
                matches.Add((MagicStrength.BaseStrength(rule), result.Description, result.MimeType, result.Extensions));
        }

        // A rule chain that produced no printable text isn't a usable identification
        // (real `file` never prints an empty line), so it's the same as no match at all.
        var withText = matches.Where(m => !string.IsNullOrEmpty(m.description)).ToList();

        if(withText.Count == 0) return MagicMatchResult.NoMatch;

        matches = withText;

        // Sort by strength descending, then by order
        (int strength, string description, string? mime, IReadOnlyList<string>? ext) best =
            matches.OrderByDescending(m => m.strength).First();

        // A leading \b had no preceding text to suppress the space of (the whole
        // chain's first printed message started with \b); just drop the marker
        // and print whatever follows it, e.g. "\b, MZ for MS-DOS" -> ", MZ for MS-DOS".
        string description = best.description.StartsWith("\\b", StringComparison.Ordinal)
                                 ? best.description[2..]
                                 : best.description;

        return new MagicMatchResult(true, description, best.mime, best.ext, best.strength);
    }

    private MatchState? EvaluateChain(MagicEntry[] entries, Stream stream, long baseOffset, ref int recursionDepth,
                                      long         parentEoffset, bool combineSiblings = false, bool flipEndian = false)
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

            if(entry.Type.Kind == MagicTypeKind.Unknown)
            {
                // Skip unsupported types
                continue;
            }

            // Resolve offset and determine the base offset for this entry's children
            long actualOffset;
            long childBaseOffset = baseOffset;

            switch(entry.Offset.Kind)
            {
                case MagicOffsetKind.Absolute when entry.Offset.Value < 0:
                    // Negative absolute offsets (continuation level 0 only) are relative to
                    // the end of the file, and establish a new base for this entry's children.
                    actualOffset    = stream.Length + entry.Offset.Value;
                    childBaseOffset = actualOffset;

                    break;

                case MagicOffsetKind.Absolute:
                    actualOffset = baseOffset + entry.Offset.Value;

                    break;

                case MagicOffsetKind.RelativeToPreviousMatch:
                    actualOffset = parentEoffset + entry.Offset.Value;

                    break;

                case MagicOffsetKind.Indirect:
                case MagicOffsetKind.RelativeIndirect:
                    // The inner offset's own leading '&' (if any) means the pointer is
                    // read relative to where the previous match finished, not relative
                    // to the current base.
                    long pointerBase = entry.Offset.IndirectPointerPositionRelative ? parentEoffset : baseOffset;
                    long pointerPos  = pointerBase + entry.Offset.Value;

                    if(!TryReadIndirectPointer(entry, stream, pointerPos, flipEndian, out long pointerValue)) continue;

                    long indirectResult =
                        ApplyIndirectOperator(pointerValue,
                                              entry.Offset.IndirectOperator,
                                              entry.Offset.IndirectAdjustment);

                    // The outer '&' (RelativeIndirect) adds the resolved value to where
                    // the previous match finished; plain Indirect uses it as-is.
                    actualOffset = entry.Offset.Kind == MagicOffsetKind.RelativeIndirect
                                       ? parentEoffset + indirectResult
                                       : indirectResult;

                    // childBaseOffset stays as baseOffset: this entry's own continuation
                    // children (deeper '>' levels in the same magic file) share the same
                    // coordinate base as this entry - only a `use` subroutine's body (or
                    // the "indirect" TYPE's restart) gets actualOffset as a new base.
                    break;

                default:
                    actualOffset = 0;

                    break;
            }

            // A "not equal" comparison against bytes/values that don't exist past EOF
            // is vacuously true in libmagic - there's nothing there to equal the
            // pattern, so "not equal" holds. E.g. msdos:97's `(0x3c.l) string !PE\0\0`
            // matches plain MS-DOS .COM/.EXE files whose e_lfanew points past EOF.
            bool outOfBounds = actualOffset < 0 || actualOffset >= stream.Length;

            bool vacuousNotEqual = outOfBounds                              &&
                                   entry.Operator == MagicOperator.NotEqual &&
                                   entry.Type.Kind is not (MagicTypeKind.Use
                                                        or MagicTypeKind.Indirect
                                                        or MagicTypeKind.Default
                                                        or MagicTypeKind.Clear
                                                        or MagicTypeKind.Unknown);

            // Skip entries with out-of-bounds offsets (other than the vacuous-NotEqual case above)
            if(outOfBounds && !vacuousNotEqual) continue;

            // Try to match this entry
            var state = new MatchState
            {
                Strength = MagicStrength.BaseStrength(entry)
            };

            var matched = false;

            if(vacuousNotEqual)
            {
                state.Description = FormatMessage(entry.MessageTemplate ?? string.Empty, string.Empty);
                if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
                if(entry.Extensions != null) state.Extensions = entry.Extensions;
                state.MatchOffset = actualOffset;
                state.MatchLength = 0;
                matched           = true;
            }
            else
            {
                switch(entry.Type.Kind)
                {
                    case MagicTypeKind.Name:
                        // Name entries always match and print their message
                        state.Description = FormatMessage(entry.MessageTemplate, null);
                        if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
                        if(entry.Extensions != null) state.Extensions = entry.Extensions;
                        state.MatchOffset = actualOffset;
                        state.MatchLength = 0;
                        matched           = true;

                        break;

                    case MagicTypeKind.Use:
                        if(entry.ResolvedUse != null)
                        {
                            recursionDepth++;

                            // A leading '^'/'\^' on the use target ("use \^elf-le") flips
                            // big/little-endian for every numeric/date/float read in the
                            // named subroutine (and anything it in turn uses/indirects into).
                            bool useFlipEndian = flipEndian ^ entry.UseFlipEndian;

                            // First, evaluate the named rule entry itself to get its message
                            // (e.g., "DOS executable (" from msdos-driver)
                            MatchState? namedRuleMessage = null;

                            if(entry.ResolvedUse.Type.Kind == MagicTypeKind.Name &&
                               !string.IsNullOrEmpty(entry.ResolvedUse.MessageTemplate))
                            {
                                namedRuleMessage = new MatchState
                                {
                                    Description = FormatMessage(entry.ResolvedUse.MessageTemplate, null),
                                    Strength    = MagicStrength.BaseStrength(entry.ResolvedUse)
                                };

                                if(entry.ResolvedUse.MimeType != null)
                                    namedRuleMessage.MimeType = entry.ResolvedUse.MimeType;

                                if(entry.ResolvedUse.Extensions != null)
                                    namedRuleMessage.Extensions = entry.ResolvedUse.Extensions;
                            }

                            // Then evaluate the children of the named rule
                            MatchState? useResult = EvaluateChain(entry.ResolvedUse.Children.ToArray(),
                                                                  stream,
                                                                  actualOffset,
                                                                  ref recursionDepth,
                                                                  0,
                                                                  true,
                                                                  useFlipEndian);

                            recursionDepth--;

                            // Combine the named rule's message with children's messages
                            string combinedDescription;

                            if(namedRuleMessage != null && useResult != null)
                                combinedDescription = JoinMessages(namedRuleMessage.Description, useResult.Description);
                            else if(namedRuleMessage != null)
                                combinedDescription = namedRuleMessage.Description;
                            else if(useResult != null)
                                combinedDescription = useResult.Description;
                            else
                                combinedDescription = string.Empty;

                            // libmagic only treats `use` as "matched" - letting sibling
                            // default/clear entries see got_match=true - if the named
                            // subroutine actually produced non-empty text (file_printf'd
                            // *m->desc). A chain that matches structurally but whose
                            // deepest entry with a message never matches (e.g. the Lepton
                            // diy-thermocam-checker float check) yields an empty
                            // description and must NOT count as a match.
                            if(!string.IsNullOrEmpty(combinedDescription))
                            {
                                state.Description = combinedDescription;
                                state.Strength    = (namedRuleMessage?.Strength ?? 0) + (useResult?.Strength ?? 0);
                                state.MimeType    = namedRuleMessage?.MimeType   ?? useResult?.MimeType;
                                state.Extensions  = namedRuleMessage?.Extensions ?? useResult?.Extensions;
                                state.MatchOffset = actualOffset;
                                state.MatchLength = 0;
                                matched           = true;
                            }
                        }

                        break;

                    case MagicTypeKind.Indirect:
                        // The "indirect" type itself does not read another pointer: actualOffset
                        // (resolved from this entry's offset spec, which may itself be an
                        // indirect/synchsafe pointer dereference) is the absolute position to
                        // restart top-level magic evaluation at, as if it were a new file.
                        if(actualOffset != 0)
                        {
                            recursionDepth++;

                            MatchState? indirectResult = EvaluateChain(_database.TopLevelRules.ToArray(),
                                                                       stream,
                                                                       actualOffset,
                                                                       ref recursionDepth,
                                                                       0,
                                                                       flipEndian: flipEndian);

                            recursionDepth--;

                            // FILE_INDIRECT only "matches" (and prints its own message,
                            // e.g. "\b, contains:") if the recursive evaluation actually
                            // produced a description.
                            if(indirectResult != null && !string.IsNullOrEmpty(indirectResult.Description))
                            {
                                string ownMessage = FormatMessage(entry.MessageTemplate, null);

                                state.Description =   JoinMessages(ownMessage, indirectResult.Description);
                                state.MimeType    ??= indirectResult.MimeType;
                                state.Extensions  ??= indirectResult.Extensions;
                                state.Strength    +=  indirectResult.Strength;
                                matched           =   true;
                            }
                        }

                        break;

                    case MagicTypeKind.Default:
                        // Default matches unconditionally and prints its own message, e.g.
                        // `>0 default x \b, MZ for MS-DOS`. It doesn't read/compare any
                        // bytes, but its resolved offset still becomes the eoffset for any
                        // children using '&'-relative offsets.
                        matched           = true;
                        state.Description = FormatMessage(entry.MessageTemplate, null);
                        if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
                        if(entry.Extensions != null) state.Extensions = entry.Extensions;
                        state.MatchOffset = actualOffset;
                        state.MatchLength = 0;

                        break;

                    case MagicTypeKind.Clear:
                        // Clear matches unconditionally and prints its own message
                        // (e.g. "\b,"), but resets the sibling-match flag for the
                        // siblings that follow it rather than setting it.
                        matched           = true;
                        state.Description = FormatMessage(entry.MessageTemplate, null);
                        if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
                        if(entry.Extensions != null) state.Extensions = entry.Extensions;
                        state.MatchOffset = actualOffset;
                        state.MatchLength = 0;

                        break;

                    default:
                        // All other types: read and compare
                        if(TryMatchEntry(entry, stream, actualOffset, state, flipEndian)) matched = true;

                        break;
                }
            }

            if(matched)
            {
                // Clear "matches" for output purposes but resets the sibling-match
                // flag for subsequent siblings instead of setting it.
                anySiblingMatched = entry.Type.Kind != MagicTypeKind.Clear;

                // Update eoffset for children
                long eoffset = state.MatchOffset + state.MatchLength;

                // Evaluate all children together (not one-by-one): default/clear
                // sibling-tracking (COND_ELSE) only works when siblings share one
                // EvaluateChain call's anySiblingMatched state, and every matching
                // sibling contributes to the description (combineSiblings).
                if(entry.Children.Count > 0)
                {
                    MatchState? childrenResult = EvaluateChain(entry.Children.ToArray(),
                                                               stream,
                                                               childBaseOffset,
                                                               ref recursionDepth,
                                                               eoffset,
                                                               true,
                                                               flipEndian);

                    if(childrenResult != null)
                    {
                        state.Description =   JoinMessages(state.Description, childrenResult.Description);
                        state.MimeType    ??= childrenResult.MimeType;
                        state.Extensions  ??= childrenResult.Extensions;
                        state.Strength    +=  childrenResult.Strength;
                    }
                }

                if(chainResult == null)
                    chainResult = state;
                else if(combineSiblings)
                {
                    // Subroutine bodies: every matching sibling contributes to the result.
                    chainResult.Description =   JoinMessages(chainResult.Description, state.Description);
                    chainResult.MimeType    ??= state.MimeType;
                    chainResult.Extensions  ??= state.Extensions;
                    chainResult.Strength    +=  state.Strength;
                }
                else
                {
                    // A rule chain producing no printable text loses to one that does
                    // (real `file` never prints an empty line for a candidate match),
                    // regardless of strength. Otherwise, highest strength wins.
                    bool stateHasText = !string.IsNullOrEmpty(state.Description);
                    bool bestHasText  = !string.IsNullOrEmpty(chainResult.Description);

                    if(stateHasText && !bestHasText)
                        chainResult                                                                           = state;
                    else if(stateHasText == bestHasText && state.Strength > chainResult.Strength) chainResult = state;
                }
            }
        }

        return chainResult;
    }

    private bool TryReadIndirectPointer(MagicEntry entry, Stream stream, long offset, bool flipEndian,
                                        out long   pointerValue)
    {
        pointerValue = 0;

        MagicOffset off = entry.Offset;

        int size = off.IndirectSizeChar switch
                   {
                       'b' or 'c' => 1,
                       's'        => 2,
                       'l'        => 4,
                       'q'        => 8,
                       'h'        => 2,
                       'm'        => 4,
                       _          => 4
                   };

        if(offset < 0 || offset + size > stream.Length) return false;

        byte[] bytes = ReadBytes(stream, offset, size);

        if(bytes.Length < size) return false;

        MagicEndian endian = FlipEndian(off.IndirectEndian, flipEndian);

        if(endian == MagicEndian.Me)
            bytes = ApplyMiddleEndian(bytes);
        else if(endian == MagicEndian.Big && BitConverter.IsLittleEndian)
            bytes                                                                   = bytes.Reverse().ToArray();
        else if(endian == MagicEndian.Little && !BitConverter.IsLittleEndian) bytes = bytes.Reverse().ToArray();

        pointerValue = size switch
                       {
                           1 => bytes[0],
                           2 => BitConverter.ToUInt16(bytes, 0),
                           4 => BitConverter.ToUInt32(bytes, 0),
                           8 => unchecked((long)BitConverter.ToUInt64(bytes, 0)),
                           _ => 0
                       };

        // ID3 "synchsafe" integer: 28-bit value packed 7 bits per byte (high bit of
        // each byte unused). Used by ID3v2 tag size fields, e.g. (6.I+10).
        if(off.IndirectSizeChar == 'i')
        {
            var v = (uint)pointerValue;

            pointerValue = (v >> 0  & 0x7f) << 0  |
                           (v >> 8  & 0x7f) << 7  |
                           (v >> 16 & 0x7f) << 14 |
                           (v >> 24 & 0x7f) << 21;
        }

        return true;
    }

    /// <summary>
    ///     Sign-extends an N-byte bit pattern (zero-extended into a ulong) to a 64-bit
    ///     signed value, matching libmagic's file_signextend() for signed numeric types.
    /// </summary>
    private static long SignExtend(ulong pattern, int sizeBytes) => sizeBytes switch
                                                                    {
                                                                        1 => (sbyte)pattern,
                                                                        2 => (short)pattern,
                                                                        4 => (int)pattern,
                                                                        _ => (long)pattern
                                                                    };

    /// <summary>
    ///     Implements libmagic's cvt_flip: when evaluating inside a `use \^name` subroutine,
    ///     big- and little-endian numeric/date/float/double types are swapped. Native and
    ///     middle-endian (Me) are unaffected.
    /// </summary>
    private static MagicEndian FlipEndian(MagicEndian endian, bool flip)
    {
        if(!flip) return endian;

        return endian switch
               {
                   MagicEndian.Big    => MagicEndian.Little,
                   MagicEndian.Little => MagicEndian.Big,
                   _                  => endian
               };
    }

    private bool TryMatchEntry(MagicEntry entry, Stream stream, long offset, MatchState state, bool flipEndian = false)
    {
        // Check bounds for fixed-size types
        int typeSize = entry.Type.SizeBytes;

        if(typeSize > 0 && offset + typeSize > stream.Length) return false;

        state.MatchOffset = offset;

        // Dispatch based on type
        return entry.Type.Kind switch
               {
                   MagicTypeKind.Byte or MagicTypeKind.Short or MagicTypeKind.Long or MagicTypeKind.Quad =>
                       TryMatchNumeric(entry, stream, offset, state, flipEndian),

                   MagicTypeKind.Float => TryMatchFloat(entry, stream, offset, state, flipEndian),

                   MagicTypeKind.Double => TryMatchDouble(entry, stream, offset, state, flipEndian),

                   MagicTypeKind.String => TryMatchString(entry, stream, offset, state),

                   MagicTypeKind.Search => TryMatchSearch(entry, stream, offset, state),

                   MagicTypeKind.Regex => TryMatchRegex(entry, stream, offset, state),

                   MagicTypeKind.PString => TryMatchPstring(entry, stream, offset, state),

                   MagicTypeKind.String16 => TryMatchString16(entry, stream, offset, state),

                   MagicTypeKind.Date
                    or MagicTypeKind.LDate
                    or MagicTypeKind.QDate
                    or MagicTypeKind.QLDate
                    or MagicTypeKind.QWDate => TryMatchDate(entry, stream, offset, state, flipEndian),

                   MagicTypeKind.MsDosDate or MagicTypeKind.MsDosTime => TryMatchMsDosDateTime(entry,
                       stream,
                       offset,
                       state,
                       flipEndian),

                   MagicTypeKind.Guid => TryMatchGuid(entry, stream, offset, state),

                   MagicTypeKind.Der => TryMatchDer(entry, stream, offset, state),

                   MagicTypeKind.Offset => TryMatchOffset(entry, offset, state),

                   _ => false
               };
    }

    private bool TryMatchNumeric(MagicEntry entry, Stream stream, long offset, MatchState state,
                                 bool       flipEndian = false)
    {
        int sizeBytes = entry.Type.SizeBytes;

        if(offset + sizeBytes > stream.Length) return false;

        // Read bytes
        byte[] bytes = ReadBytes(stream, offset, sizeBytes);

        if(bytes.Length < sizeBytes) return false;

        // Apply endianness
        MagicEndian endian = FlipEndian(entry.Type.Endian, flipEndian);

        if(endian == MagicEndian.Big && BitConverter.IsLittleEndian)
            bytes = bytes.Reverse().ToArray();
        else if(endian == MagicEndian.Little && !BitConverter.IsLittleEndian)
            bytes                               = bytes.Reverse().ToArray();
        else if(endian == MagicEndian.Me) bytes = ApplyMiddleEndian(bytes);

        // Read the raw bit pattern, zero-extended to 64 bits.
        ulong pattern = entry.Type.Kind switch
                        {
                            MagicTypeKind.Byte  => bytes[0],
                            MagicTypeKind.Short => BitConverter.ToUInt16(bytes, 0),
                            MagicTypeKind.Long  => BitConverter.ToUInt32(bytes, 0),
                            MagicTypeKind.Quad  => BitConverter.ToUInt64(bytes, 0),
                            _                   => 0
                        };

        // Apply mask as a same-width bit-pattern AND, then sign-extend (or zero-extend
        // for unsigned types) the masked pattern to a 64-bit value. Order matters: a
        // mask like "lelong&0xfffffffe 0xfeedface" must be applied to the 32-bit pattern
        // before sign extension, matching libmagic's mconvert()+file_signextend().
        if(entry.Type.Mask.HasValue) pattern &= entry.Type.Mask.Value;

        long value = entry.Type.Unsigned ? (long)pattern : SignExtend(pattern, sizeBytes);

        // Apply numeric divisor/modulo suffixes (e.g. ubyte/10, ubyte%10)
        if(entry.Type.NumericDivisor is long divisor && divisor != 0) value /= divisor;
        if(entry.Type.NumericModulo is long modulo   && modulo  != 0) value %= modulo;

        // Apply type-level value adjustment (e.g. byte+2 means add 2 to the value, used for offsets/addresses)
        value += entry.Type.TypeAdjustment;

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

    /// <summary>
    ///     The "offset" pseudo-type: compares this entry's own resolved absolute
    ///     file offset (optionally reduced by "%N"/"&amp;N" suffixes) against the
    ///     operand, without reading any bytes. Used by libmagic to branch on
    ///     alignment (e.g. "offset%0x10 0x0").
    /// </summary>
    private bool TryMatchOffset(MagicEntry entry, long offset, MatchState state)
    {
        long value = offset;

        if(entry.Type.Mask.HasValue) value                                  &= (long)entry.Type.Mask.Value;
        if(entry.Type.NumericDivisor is long divisor && divisor != 0) value /= divisor;
        if(entry.Type.NumericModulo is long modulo   && modulo  != 0) value %= modulo;

        value += entry.Type.TypeAdjustment;

        state.MatchOffset = offset;
        state.MatchLength = 0;

        if(entry.Operator == MagicOperator.Always)
        {
            state.Description = FormatMessage(entry.MessageTemplate, value);
            if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
            if(entry.Extensions != null) state.Extensions = entry.Extensions;

            return true;
        }

        if(entry.ComparisonNumeric == null) return false;

        long offsetCompareValue = entry.ComparisonNumeric.Value;

        bool offsetMatches = entry.Operator switch
                             {
                                 MagicOperator.Equal      => value                        == offsetCompareValue,
                                 MagicOperator.NotEqual   => value                        != offsetCompareValue,
                                 MagicOperator.Less       => value                        < offsetCompareValue,
                                 MagicOperator.Greater    => value                        > offsetCompareValue,
                                 MagicOperator.AndAllBits => (value & offsetCompareValue) == offsetCompareValue,
                                 MagicOperator.XorAnyBits => (value ^ offsetCompareValue) != 0,
                                 _                        => false
                             };

        if(offsetMatches)
        {
            state.Description = FormatMessage(entry.MessageTemplate, value);
            if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
            if(entry.Extensions != null) state.Extensions = entry.Extensions;
        }

        return offsetMatches;
    }

    private bool TryMatchFloat(MagicEntry entry, Stream stream, long offset, MatchState state, bool flipEndian = false)
    {
        if(offset + 4 > stream.Length) return false;

        byte[] bytes = ReadBytes(stream, offset, 4);

        if(bytes.Length < 4) return false;

        MagicEndian endian = FlipEndian(entry.Type.Endian, flipEndian);

        if(endian == MagicEndian.Big && BitConverter.IsLittleEndian)
            bytes                                                                   = bytes.Reverse().ToArray();
        else if(endian == MagicEndian.Little && !BitConverter.IsLittleEndian) bytes = bytes.Reverse().ToArray();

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

    private bool TryMatchDouble(MagicEntry entry, Stream stream, long offset, MatchState state, bool flipEndian = false)
    {
        if(offset + 8 > stream.Length) return false;

        byte[] bytes = ReadBytes(stream, offset, 8);

        if(bytes.Length < 8) return false;

        MagicEndian endian = FlipEndian(entry.Type.Endian, flipEndian);

        if(endian == MagicEndian.Big && BitConverter.IsLittleEndian)
            bytes                                                                   = bytes.Reverse().ToArray();
        else if(endian == MagicEndian.Little && !BitConverter.IsLittleEndian) bytes = bytes.Reverse().ToArray();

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

    private bool TryMatchString(MagicEntry entry, Stream stream, long offset, MatchState state)
    {
        if(entry.ComparisonBytes == null || entry.ComparisonBytes.Length == 0)
        {
            // "string/N x ... %s ..." with no comparison pattern: per libmagic's
            // magiccheck, the "x" relation always matches. The /N (str_range) bytes
            // at this offset are read, truncated at the first NUL, and trimmed of
            // surrounding whitespace to fill in %s. There's no comparison string,
            // so vallen/matchLength is 0.
            if(entry.Operator != MagicOperator.Always) return false;
            if(offset < 0 || offset > stream.Length) return false;

            int    strRange = entry.Type.SearchRange ?? 0;
            byte[] raw;

            if(strRange > 0)
            {
                raw = ReadBytes(stream, offset, strRange);

                int stop          = FindStringEnd(raw);
                if(stop >= 0) raw = raw[..stop];
            }
            else
            {
                // No /N str_range given: read up to the first NUL/control byte (or a
                // sanity cap), same as the relational-operator %s extraction below.
                long stringEnd = FindStringEnd(stream, offset);
                var  strLength = (int)(stringEnd - offset);

                raw = strLength > 0 ? ReadBytes(stream, offset, strLength) : [];
            }

            string extracted = FormatPrintableBytes(raw);

            state.MatchLength = 0;
            state.Description = FormatMessage(entry.MessageTemplate ?? string.Empty, extracted);
            if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
            if(entry.Extensions != null) state.Extensions = entry.Extensions;

            return true;
        }

        byte[] pattern = entry.ComparisonBytes;

        // Relational operators on string compare the bytes themselves: libmagic's
        // file_strncmp computes the signed difference of the first differing byte
        // (file byte minus pattern byte), and '>'/'<' test that difference against 0.
        if(entry.Operator is MagicOperator.Greater or MagicOperator.Less)
        {
            var compareLength = (int)Math.Min(pattern.Length, stream.Length - offset);

            if(compareLength < 0) return false;

            byte[] compareBytes = ReadBytes(stream, offset, compareLength);

            var diff = 0;

            for(var i = 0; i < compareBytes.Length; i++)
            {
                diff = compareBytes[i] - pattern[i];

                if(diff != 0) break;
            }

            if(diff == 0 && compareLength < pattern.Length) diff = -1;

            bool relMatches = entry.Operator == MagicOperator.Greater ? diff > 0 : diff < 0;

            if(!relMatches) return false;

            state.MatchLength = compareLength;

            // For relational operators on strings with %s in the message, extract the null-terminated string
            string relationalExtractedStr = string.Empty;

            if(entry.MessageTemplate != null && StringFormatRegex.IsMatch(entry.MessageTemplate))
            {
                // Read until the first NUL/control byte, end of file, or a sanity cap
                long stringEnd = FindStringEnd(stream, offset);
                var  strLength = (int)(stringEnd - offset);

                if(strLength > 0) relationalExtractedStr = FormatPrintableBytes(ReadBytes(stream, offset, strLength));
            }

            state.Description = FormatMessage(entry.MessageTemplate ?? string.Empty, relationalExtractedStr);
            if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
            if(entry.Extensions != null) state.Extensions = entry.Extensions;

            return true;
        }

        if(offset + pattern.Length > stream.Length) return false;

        byte[] fileBytes = ReadBytes(stream, offset, pattern.Length);

        if(fileBytes.Length < pattern.Length) return false;

        bool matches = BytesEqual(fileBytes, pattern, entry.Type.StringFlags);
        state.MatchLength = pattern.Length;

        // The "x" (Always) operator always succeeds; "=" succeeds when the bytes
        // match the pattern; "!" succeeds when they DON'T (this is the inverse of
        // "=", not an additional condition on top of it).
        bool ruleSatisfied = entry.Operator switch
                             {
                                 MagicOperator.Equal    => matches,
                                 MagicOperator.NotEqual => !matches,
                                 MagicOperator.Always   => true,
                                 _                      => matches
                             };

        if(!ruleSatisfied) return false;

        // Only extract file bytes if the message template needs them (%s)
        string extractedStr = entry.MessageTemplate != null && StringFormatRegex.IsMatch(entry.MessageTemplate)
                                  ? Encoding.Latin1.GetString(fileBytes)
                                  : string.Empty;

        state.Description = FormatMessage(entry.MessageTemplate ?? string.Empty, extractedStr);
        if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
        if(entry.Extensions != null) state.Extensions = entry.Extensions;

        return true;
    }

    private bool TryMatchSearch(MagicEntry entry, Stream stream, long offset, MatchState state)
    {
        if(entry.ComparisonBytes == null || entry.ComparisonBytes.Length == 0) return false;

        byte[] pattern     = entry.ComparisonBytes;
        int    searchRange = entry.Type.SearchRange ?? (int)Math.Min(stream.Length - offset, 4096);

        // Read the whole search window in one go and scan it locally.
        long   windowLen = Math.Max(0, Math.Min(searchRange + pattern.Length - 1, stream.Length - offset));
        byte[] window    = ReadBytes(stream, offset, (int)windowLen);

        long limit = Math.Min(searchRange, window.Length - pattern.Length + 1);

        for(long i = 0; i < limit; i++)
        {
            byte[] fileBytes = window[(int)i..(int)(i + pattern.Length)];

            if(BytesEqual(fileBytes, pattern, entry.Type.StringFlags))
            {
                state.MatchLength = pattern.Length;
                state.MatchOffset = offset + i;
                state.Description = FormatMessage(entry.MessageTemplate, "");
                if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
                if(entry.Extensions != null) state.Extensions = entry.Extensions;

                return true;
            }
        }

        return false;
    }

    private bool TryMatchRegex(MagicEntry entry, Stream stream, long offset, MatchState state)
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

        long   endPos      = Math.Min(offset + (entry.Type.SearchRange ?? 4096), stream.Length);
        byte[] searchBytes = ReadBytes(stream, offset, (int)(endPos - offset));
        string searchText  = Encoding.Latin1.GetString(searchBytes);

        Match match = entry.CompiledRegex.Match(searchText);

        if(match.Success)
        {
            state.MatchLength = match.Length;
            state.MatchOffset = offset + match.Index;

            // %s is the entire regex match (not a capture group) - e.g. for
            // "regex/T =^CWSDPMI(\ [^\ ]+\ )?" matching "CWSDPMI r5 ", %s is
            // "CWSDPMI r5 " (trimmed to "CWSDPMI r5" by the /T flag below), not
            // just the optional group's " r5 ".
            string extractedStr = match.Value;

            if(entry.Type.StringFlags.HasFlag(StringFlags.TrimSpaces)) extractedStr = extractedStr.Trim();

            state.Description = FormatMessage(entry.MessageTemplate, extractedStr);
            if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
            if(entry.Extensions != null) state.Extensions = entry.Extensions;

            return true;
        }

        return false;
    }

    private bool TryMatchPstring(MagicEntry entry, Stream stream, long offset, MatchState state)
    {
        // Read length prefix
        int lengthSize = entry.Type.PstringLengthKind switch
                         {
                             'H' => 2,
                             'L' => 4,
                             'J' => 4,
                             _   => 1
                         };

        if(offset + lengthSize > stream.Length) return false;

        byte[] lengthBytes = ReadBytes(stream, offset, lengthSize);

        if(lengthBytes.Length < lengthSize) return false;

        long stringLength = entry.Type.PstringLengthKind switch
                            {
                                'b' => lengthBytes[0],
                                'H' => BitConverter.ToUInt16(lengthBytes, 0),
                                'L' => BitConverter.ToUInt32(lengthBytes, 0),
                                'J' => BitConverter.ToUInt32(lengthBytes, 0),
                                _   => 0
                            };

        if(offset + lengthSize + stringLength > stream.Length) return false;

        byte[] stringBytes = ReadBytes(stream, offset + lengthSize, (int)stringLength);

        if(stringBytes.Length < stringLength) return false;

        string extractedStr = Encoding.Latin1.GetString(stringBytes);

        // Compare against pattern unless operator is "always match" (x)
        if(entry.Operator is MagicOperator.Greater or MagicOperator.Less)
        {
            if(entry.ComparisonNumeric is not long compareLength) return false;

            if(entry.Operator == MagicOperator.Greater && !(stringLength > compareLength)) return false;
            if(entry.Operator == MagicOperator.Less    && !(stringLength < compareLength)) return false;
        }
        else if(entry.Operator != MagicOperator.Always)
        {
            byte[] pattern = entry.ComparisonBytes ?? Array.Empty<byte>();

            bool matches = pattern.Length     > 0               &&
                           stringBytes.Length >= pattern.Length &&
                           BytesEqual(stringBytes[..pattern.Length], pattern, entry.Type.StringFlags);

            if(entry.Operator == MagicOperator.Equal    && !matches) return false;
            if(entry.Operator == MagicOperator.NotEqual && matches) return false;
        }

        state.MatchLength = lengthSize + (int)stringLength;
        state.Description = FormatMessage(entry.MessageTemplate, extractedStr);
        if(entry.MimeType   != null) state.MimeType   = entry.MimeType;
        if(entry.Extensions != null) state.Extensions = entry.Extensions;

        return true;
    }

    private bool TryMatchString16(MagicEntry entry, Stream stream, long offset, MatchState state)
    {
        if(entry.ComparisonBytes == null || entry.ComparisonBytes.Length == 0) return false;

        // UTF-16 comparison
        int byteLength = entry.ComparisonBytes.Length * 2;

        if(offset + byteLength > stream.Length) return false;

        byte[] bytes = ReadBytes(stream, offset, byteLength);

        if(bytes.Length < byteLength) return false;

        Encoding encoding   = entry.Type.Endian == MagicEndian.Little ? Encoding.Unicode : Encoding.BigEndianUnicode;
        string   fileStr    = encoding.GetString(bytes);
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

    private bool TryMatchDate(MagicEntry entry, Stream stream, long offset, MatchState state, bool flipEndian = false)
    {
        int dateSize = entry.Type.Kind == MagicTypeKind.Quad   ||
                       entry.Type.Kind == MagicTypeKind.QLDate ||
                       entry.Type.Kind == MagicTypeKind.QWDate
                           ? 8
                           : 4;

        if(offset + dateSize > stream.Length) return false;

        byte[] dateBytes = ReadBytes(stream, offset, dateSize);

        if(dateBytes.Length < dateSize) return false;

        MagicEndian endian = FlipEndian(entry.Type.Endian, flipEndian);

        if(endian == MagicEndian.Big && BitConverter.IsLittleEndian)
            dateBytes = dateBytes.Reverse().ToArray();
        else if(endian == MagicEndian.Little && !BitConverter.IsLittleEndian)
            dateBytes                               = dateBytes.Reverse().ToArray();
        else if(endian == MagicEndian.Me) dateBytes = ApplyMiddleEndian(dateBytes);

        long epochSeconds = entry.Type.Kind switch
                            {
                                MagicTypeKind.Date   => BitConverter.ToInt32(dateBytes, 0),
                                MagicTypeKind.LDate  => BitConverter.ToInt32(dateBytes, 0),
                                MagicTypeKind.QDate  => BitConverter.ToInt64(dateBytes, 0),
                                MagicTypeKind.QLDate => BitConverter.ToInt64(dateBytes, 0),
                                MagicTypeKind.QWDate => BitConverter.ToInt32(dateBytes, 0),
                                _                    => 0
                            };

        state.MatchLength = dateSize;

        // Compare, same as TryMatchNumeric: "x" always matches; other operators
        // (commonly ">0", e.g. gzip's "last modified" only printed if mtime != 0)
        // compare the epoch value against the magic-database operand.
        if(entry.Operator != MagicOperator.Always)
        {
            if(entry.ComparisonNumeric == null) return false;

            long compareValue = entry.ComparisonNumeric.Value;

            bool matches = entry.Operator switch
                           {
                               MagicOperator.Equal      => epochSeconds                  == compareValue,
                               MagicOperator.NotEqual   => epochSeconds                  != compareValue,
                               MagicOperator.Less       => epochSeconds                  < compareValue,
                               MagicOperator.Greater    => epochSeconds                  > compareValue,
                               MagicOperator.AndAllBits => (epochSeconds & compareValue) == compareValue,
                               MagicOperator.XorAnyBits => (epochSeconds ^ compareValue) != 0,
                               _                        => false
                           };

            if(!matches) return false;
        }

        try
        {
            DateTime dt = DateTimeOffset.FromUnixTimeSeconds(epochSeconds).DateTime;

            // ctime pads the day-of-month to width 2 with a leading space
            // (e.g. "May  8" for the 8th, "May 16" for the 16th).
            string dayStr  = dt.Day < 10 ? $" {dt.Day}" : dt.Day.ToString();
            string dateStr = dt.ToString("ddd MMM ") + dayStr + dt.ToString(" HH:mm:ss yyyy");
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

    private bool TryMatchMsDosDateTime(MagicEntry entry, Stream stream, long offset, MatchState state,
                                       bool       flipEndian = false)
    {
        if(offset + 2 > stream.Length) return false;

        byte[] bytes = ReadBytes(stream, offset, 2);

        if(bytes.Length < 2) return false;

        MagicEndian endian = FlipEndian(entry.Type.Endian, flipEndian);

        if(endian == MagicEndian.Big && BitConverter.IsLittleEndian)
            bytes                                                                   = bytes.Reverse().ToArray();
        else if(endian == MagicEndian.Little && !BitConverter.IsLittleEndian) bytes = bytes.Reverse().ToArray();

        var value = BitConverter.ToUInt16(bytes, 0);
        state.MatchLength = 2;

        string dateTimeStr;

        if(entry.Type.Kind == MagicTypeKind.MsDosDate)
        {
            int day   = value      & 0x1F;
            int month = value >> 5 & 0x0F;
            int year  = (value >> 9 & 0x7F) + 1980;

            string[] monthNames = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
            string   monthName  = month is >= 1 and <= 12 ? monthNames[month - 1] : "???";

            dateTimeStr = $"{monthName} {day,2} {year}";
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

    private bool TryMatchGuid(MagicEntry entry, Stream stream, long offset, MatchState state)
    {
        if(entry.ComparisonBytes == null || entry.ComparisonBytes.Length != 16) return false;

        if(offset + 16 > stream.Length) return false;

        byte[] fileBytes = ReadBytes(stream, offset, 16);

        if(fileBytes.Length < 16) return false;

        bool matches = fileBytes.SequenceEqual(entry.ComparisonBytes);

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

    private bool TryMatchDer(MagicEntry entry, Stream stream, long offset, MatchState state) =>

        // DER matching is not fully implemented - skip for now
        // A complete implementation would parse ASN.1 BER/DER structures
        false;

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

    /// <summary>
    ///     Applies the operator from an indirect offset spec (e.g. the "*16" in
    ///     "(8.s*16)") to the value read from the indirect pointer location.
    /// </summary>
    private static long ApplyIndirectOperator(long value, char op, long operand) => op switch
        {
            '+' => value + operand,
            '-' => value - operand,
            '*' => value * operand,
            '/' => operand != 0 ? value / operand : value,
            '%' => operand != 0 ? value % operand : value,
            '&' => value & operand,
            '|' => value | operand,
            '^' => value ^ operand,
            _   => value
        };

    /// <summary>
    ///     Reads up to <paramref name="count" /> bytes starting at <paramref name="offset" />
    ///     from anywhere in the stream, seeking as needed. Returns a shorter array
    ///     (possibly empty) if the read would go past EOF or the request is out of range.
    /// </summary>
    private static byte[] ReadBytes(Stream stream, long offset, int count)
    {
        if(offset < 0 || count <= 0 || offset >= stream.Length) return [];

        count = (int)Math.Min(count, stream.Length - offset);

        stream.Position = offset;

        var buf       = new byte[count];
        var totalRead = 0;

        while(totalRead < count)
        {
            int read = stream.Read(buf, totalRead, count - totalRead);

            if(read == 0) break;

            totalRead += read;
        }

        if(totalRead < count) Array.Resize(ref buf, totalRead);

        return buf;
    }

    /// <summary>
    ///     A %s extraction (libmagic's getstr) stops at the first NUL byte or any
    ///     C0 control byte (0x00-0x1F) or DEL (0x7F) - bytes >= 0x80 are kept and
    ///     later rendered as octal escapes by <see cref="FormatPrintableBytes" />.
    /// </summary>
    private static bool IsStringTerminator(byte b) => b <= 0x1F || b == 0x7F;

    /// <summary>
    ///     Finds the offset of the first string-terminating byte (see
    ///     <see cref="IsStringTerminator" />) at or after <paramref name="start" />,
    ///     scanning at most <paramref name="maxScan" /> bytes. Returns
    ///     <paramref name="start" /> + maxScan (capped to stream length) if none found.
    /// </summary>
    private static long FindStringEnd(Stream stream, long start, long maxScan = 65536)
    {
        long end = Math.Min(stream.Length, start + maxScan);

        const int chunkSize = 4096;

        for(long pos = start; pos < end; pos += chunkSize)
        {
            var    len   = (int)Math.Min(chunkSize, end - pos);
            byte[] chunk = ReadBytes(stream, pos, len);

            for(var i = 0; i < chunk.Length; i++)
            {
                if(IsStringTerminator(chunk[i])) return pos + i;
            }

            if(chunk.Length < len) return pos + chunk.Length;
        }

        return end;
    }

    /// <summary>
    ///     Finds the index of the first string-terminating byte (see
    ///     <see cref="IsStringTerminator" />) in <paramref name="bytes" />, or
    ///     -1 if none.
    /// </summary>
    private static int FindStringEnd(byte[] bytes)
    {
        for(var i = 0; i < bytes.Length; i++)
        {
            if(IsStringTerminator(bytes[i])) return i;
        }

        return -1;
    }

    /// <summary>
    ///     Renders extracted %s bytes the way libmagic's file_printable() does:
    ///     printable ASCII (0x20-0x7E) as-is, everything else as a 3-digit octal
    ///     escape (e.g. 0xC3 -> "\303").
    /// </summary>
    private static string FormatPrintableBytes(byte[] raw)
    {
        if(raw.Length == 0) return string.Empty;

        var sb = new StringBuilder(raw.Length);

        foreach(byte b in raw) sb.Append(FormatPrintableByte(b));

        return sb.ToString();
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

        string result = template;

        if(value is long longValue)
        {
            result = NumericFormatRegex.Replace(result,
                                                match =>
                                                {
                                                    string flags     = match.Groups[1].Value;
                                                    string widthStr  = match.Groups[2].Value;
                                                    string precStr   = match.Groups[3].Value;
                                                    string lengthMod = match.Groups[4].Value;
                                                    char   conv      = match.Groups[5].Value[0];
                                                    bool   leftAlign = flags.Contains('-');
                                                    bool   showSign  = flags.Contains('+');
                                                    bool   space     = flags.Contains(' ');
                                                    bool   zeroPad   = flags.Contains('0') && !leftAlign;
                                                    bool   alternate = flags.Contains('#');
                                                    int    width     = int.TryParse(widthStr, out int w) ? w : 0;
                                                    int    precision = int.TryParse(precStr,  out int p) ? p : -1;

                                                    // Without an explicit 64-bit length modifier (ll/q/j), libmagic
                                                    // prints %u/%x/%X/%o/%d/%i as a 32-bit (unsigned) int, so a
                                                    // negative 64-bit value (e.g. a sign-extended beshort) must be
                                                    // truncated to 32 bits first - e.g. beshort -2 with "%04u"
                                                    // prints "4294967294", not "18446744073709551614".
                                                    bool is64Bit     = lengthMod is "ll" or "q" or "j";
                                                    long scaledValue = is64Bit ? longValue : unchecked((int)longValue);

                                                    string formatted =
                                                        FormatNumericValue(scaledValue,
                                                                           conv,
                                                                           precision,
                                                                           alternate,
                                                                           is64Bit);

                                                    // Apply sign/space for signed formats (before width padding)
                                                    if(conv == 'd' || conv == 'i')
                                                    {
                                                        if(scaledValue >= 0)
                                                        {
                                                            if(showSign)
                                                                formatted            = "+" + formatted;
                                                            else if(space) formatted = " " + formatted;
                                                        }
                                                    }

                                                    // Apply field width padding
                                                    if(width > formatted.Length)
                                                    {
                                                        if(leftAlign)
                                                            formatted = formatted.PadRight(width);
                                                        else if(zeroPad &&
                                                                (conv == 'd' ||
                                                                 conv == 'i' ||
                                                                 conv == 'x' ||
                                                                 conv == 'X' ||
                                                                 conv == 'o' ||
                                                                 conv == 'u'))
                                                        {
                                                            // Zero-padding: handle sign/prefix separately
                                                            if(formatted.StartsWith('-') ||
                                                               formatted.StartsWith('+') ||
                                                               formatted.StartsWith(' '))
                                                            {
                                                                var sign = formatted[0].ToString();

                                                                formatted = sign +
                                                                            formatted[1..].PadLeft(width - 1, '0');
                                                            }
                                                            else if(formatted.StartsWith("0x") ||
                                                                    formatted.StartsWith("0X"))
                                                            {
                                                                string prefix = formatted[..2];

                                                                formatted = prefix +
                                                                            formatted[2..].PadLeft(width - 2, '0');
                                                            }
                                                            else
                                                                formatted = formatted.PadLeft(width, '0');
                                                        }
                                                        else
                                                            formatted = formatted.PadLeft(width);
                                                    }

                                                    return formatted;
                                                });
        }
        else if(value is double doubleValue)
        {
            result = result.Replace("%d", ((long)doubleValue).ToString());
            result = result.Replace("%f", doubleValue.ToString("F6"));
        }
        else if(value is string stringValue)
        {
            // Use regex to handle %s with width/precision like %-10.5s
            result = StringFormatRegex.Replace(result,
                                               match =>
                                               {
                                                   string widthStr = match.Groups[1].Value;
                                                   string precStr  = match.Groups[2].Value;

                                                   int width     = int.TryParse(widthStr, out int w) ? w : 0;
                                                   int precision = int.TryParse(precStr,  out int p) ? p : -1;

                                                   string formatted = stringValue;

                                                   // Apply precision (max length)
                                                   if(precision >= 0 && formatted.Length > precision)
                                                       formatted = formatted[..precision];

                                                   // Apply width padding (simplified: just left-align for now)
                                                   if(width > formatted.Length) formatted = formatted.PadRight(width);

                                                   return formatted;
                                               });
        }

        return result;
    }

    /// <summary>
    ///     Formats a byte for %c: libmagic's file_printable() renders non-printable
    ///     bytes (outside the printable ASCII range 0x20-0x7E) as 3-digit octal
    ///     escapes (e.g. 0xFF -> "\377") rather than the raw character.
    /// </summary>
    private static string FormatPrintableByte(byte b) => b is >= 0x20 and <= 0x7E
                                                             ? ((char)b).ToString()
                                                             : $"\\{Convert.ToString(b, 8).PadLeft(3, '0')}";

    private string FormatNumericValue(long value, char format, int precision, bool alternate, bool is64Bit = true)
    {
        string formatted = format switch
                           {
                               'd' or 'i' => value.ToString(),
                               'u'        => (is64Bit ? (ulong)value : (uint)(int)value).ToString(),
                               'x'        => (is64Bit ? (ulong)value : (uint)(int)value).ToString("x"),
                               'X'        => (is64Bit ? (ulong)value : (uint)(int)value).ToString("X"),
                               'o'        => ConvertToBase(is64Bit ? Math.Abs(value) : (uint)(int)value, 8, -1),
                               'c'        => FormatPrintableByte((byte)(value & 0xFF)),
                               _          => value.ToString()
                           };

        // Apply precision (minimum digit count for numeric formats)
        if(precision >= 0 &&
           (format == 'x' || format == 'X' || format == 'o' || format == 'd' || format == 'i' || format == 'u'))
            if(formatted.Length < precision)
                formatted = formatted.PadLeft(precision, '0');

        // Apply alternate form (printf's "#" flag adds the 0x/0X prefix only
        // when the value is non-zero - "%#x" of 0 prints "0", not "0x0")
        if(alternate && format == 'x' && formatted != "0")
            formatted = "0x" + formatted;
        else if(alternate && format == 'X' && formatted != "0")
            formatted                                                     = "0X" + formatted;
        else if(alternate && format == 'o' && formatted != "0") formatted = "0"  + formatted;

        return formatted;
    }

    private string ConvertToBase(long value, int baseNum, int precision)
    {
        if(value == 0) return "0";

        var digits = "0123456789abcdefghijklmnopqrstuvwxyz";
        var result = new StringBuilder();

        while(value > 0)
        {
            result.Insert(0, digits[(int)(value % baseNum)]);
            value /= baseNum;
        }

        var output                                             = result.ToString();
        if(precision >= 0 && output.Length < precision) output = output.PadLeft(precision, '0');

        return output;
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