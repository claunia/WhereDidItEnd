namespace WhereDidItEnd.Plugins.Magic;

public enum MagicOperator
{
    Equal,      // =
    NotEqual,   // != or !
    Less,       // <
    Greater,    // >
    AndAllBits, // & (all bits set)
    XorAnyBits, // ^ (any bits set)
    Always      // x (unconditional match)
}