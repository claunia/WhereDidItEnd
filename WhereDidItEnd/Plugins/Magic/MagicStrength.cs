namespace WhereDidItEnd.Plugins.Magic;

/// <summary>
///     Represents a strength modifier from !:strength annotation (e.g., +5, -10, *2, /2).
///     Applied to the computed base strength of a rule match.
///     Also contains the strength calculation algorithm from libmagic.
/// </summary>
public readonly record struct MagicStrength(char Operator, int Operand)
{
    /// <summary>
    ///     MULT constant from libmagic: base unit for strength calculation.
    /// </summary>
    private const int MULT = 10;

    /// <summary>
    ///     Default base strength for a successful match (per libmagic: 2 * MULT where MULT=10).
    /// </summary>
    public const int DefaultBaseStrength = 2 * MULT;

    /// <summary>
    ///     Apply this strength modifier to a base value.
    /// </summary>
    public int ApplyTo(int baseStrength) => Operator switch
                                            {
                                                '+' => baseStrength + Operand,
                                                '-' => baseStrength - Operand,
                                                '*' => baseStrength * Operand,
                                                '/' => Operand != 0 ? baseStrength / Operand : baseStrength,
                                                _   => baseStrength
                                            };

    /// <summary>
    ///     Calculate the base strength of a magic entry before applying strength annotations.
    ///     Implements apprentice_magic_strength_1 from libmagic's apprentice.c.
    /// </summary>
    public static int BaseStrength(MagicEntry entry)
    {
        int strength = DefaultBaseStrength; // baseline = 2 * MULT

        // Strength contribution by type
        int typeSize = entry.Type.SizeBytes;

        int typeContribution = entry.Type.Kind switch
                               {
                                   // Numeric types: add typesize * MULT
                                   MagicTypeKind.Byte
                                    or MagicTypeKind.Short
                                    or MagicTypeKind.Long
                                    or MagicTypeKind.Quad
                                    or MagicTypeKind.Float
                                    or MagicTypeKind.Double
                                    or MagicTypeKind.Date
                                    or MagicTypeKind.LDate
                                    or MagicTypeKind.QDate
                                    or MagicTypeKind.QLDate
                                    or MagicTypeKind.QWDate
                                    or MagicTypeKind.MsDosDate
                                    or MagicTypeKind.MsDosTime => typeSize * MULT,

                                   // String types: add vallen * MULT
                                   MagicTypeKind.String or MagicTypeKind.PString =>
                                       (entry.ComparisonBytes?.Length ?? 0) * MULT,

                                   // String16: add vallen * MULT / 2
                                   MagicTypeKind.String16 => (entry.ComparisonBytes?.Length ?? 0) * MULT / 2,

                                   // Search: add vallen * max(MULT / vallen, 1)
                                   MagicTypeKind.Search => GetSearchStrength(entry),

                                   // Regex: count non-magic chars (simplified: just byte length)
                                   MagicTypeKind.Regex => entry.ComparisonBytes?.Length ?? 0,

                                   // DER: add MULT
                                   MagicTypeKind.Der => MULT,

                                   // Use, Name, Indirect, Clear: no contribution
                                   MagicTypeKind.Use
                                    or MagicTypeKind.Name
                                    or MagicTypeKind.Indirect
                                    or MagicTypeKind.Clear => 0,

                                   // GUID: add typesize * MULT
                                   MagicTypeKind.Guid => 16 * MULT,

                                   // Unknown/Default: no contribution
                                   _ => 0
                               };

        strength += typeContribution;

        // Strength adjustment by operator (reln in libmagic)
        int operatorContribution = entry.Operator switch
                                   {
                                       // x and ! operators reduce strength to 0 for unconditional matches
                                       MagicOperator.Always when entry.ComparisonNumeric == null &&
                                                                 entry.ComparisonBytes == null &&
                                                                 entry.ComparisonFloat == null => -strength, // Set to 0

                                       // = (exact match): add MULT
                                       MagicOperator.Equal => MULT,

                                       // > and < (comparison): subtract 2 * MULT
                                       MagicOperator.Greater or MagicOperator.Less => -2 * MULT,

                                       // & and ^ (masking): subtract MULT
                                       MagicOperator.AndAllBits or MagicOperator.XorAnyBits => -MULT,

                                       // NotEqual (!): penalize
                                       MagicOperator.NotEqual => -MULT,

                                       _ => 0
                                   };

        strength += operatorContribution;

        // Clamp to non-negative
        if(strength < 0) strength = 0;

        // Apply !:strength annotation if present
        if(entry.Strength != null) strength = entry.Strength.Value.ApplyTo(strength);

        return strength;
    }

    private static int GetSearchStrength(MagicEntry entry)
    {
        int len = entry.ComparisonBytes?.Length ?? 0;

        if(len == 0) return 0;

        return len * Math.Max(MULT / len, 1);
    }
}