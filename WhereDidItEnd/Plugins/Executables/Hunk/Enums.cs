namespace WhereDidItEnd.Plugins.Executables.Hunk;

public enum HunkKind : uint
{
    Unit         = 999,
    Name         = 1000,
    Code         = 1001,
    Data         = 1002,
    Bss          = 1003,
    Reloc32      = 1004,
    Reloc16      = 1005,
    Reloc8       = 1006,
    Ext          = 1007,
    Symbol       = 1008,
    Debug        = 1009,
    End          = 1010,
    Header       = 1011,
    Overlay      = 1013,
    Break        = 1014,
    DRel32       = 1015,
    DRel16       = 1016,
    DRel8        = 1017,
    Lib          = 1018,
    Index        = 1019,
    Reloc32Short = 1020,
    RelReloc32   = 1021,
    AbsReloc16   = 1022,
    PpcCode      = 1257,
    RelReloc26   = 1260
}

[Flags]
public enum HunkMemoryFlags : uint
{
    None     = 0,
    Advisory = 0x20000000,
    Chip     = 0x40000000,
    Fast     = 0x80000000
}

public enum HunkSegmentKind
{
    Code,
    Data,
    Bss,
    PpcCode
}