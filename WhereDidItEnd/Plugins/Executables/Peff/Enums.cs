namespace WhereDidItEnd.Plugins.Executables.Peff;

public enum PeffSectionKind : byte
{
    Code           = 0,
    UnpackedData   = 1,
    PackedData     = 2,
    Constant       = 3,
    Loader         = 4,
    Debug          = 5,
    ExecutableData = 6,
    Exception      = 7,
    Traceback      = 8
}

public enum PeffShareKind : byte
{
    None      = 0,
    Process   = 1,
    Global    = 4,
    Protected = 5
}

public enum PeffSymbolClass : byte
{
    Code      = 0x00,
    Data      = 0x01,
    TVector   = 0x02,
    TOC       = 0x03,
    Glue      = 0x04,
    Undefined = 0x0F
}