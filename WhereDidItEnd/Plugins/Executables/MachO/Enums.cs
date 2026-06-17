namespace WhereDidItEnd.Plugins.Executables.MachO;

public enum MachOFileType : uint
{
    Object = 0x1,
    Execute = 0x2,
    Fvmlib = 0x3,
    Core = 0x4,
    Preload = 0x5,
    Dylib = 0x6,
    Dylinker = 0x7,
    Bundle = 0x8,
    DylibStub = 0x9,
    Dsym = 0xA,
    KextBundle = 0xB,
    Fileset = 0xC
}

public enum MachOLoadCommand : uint
{
    Segment = 0x1,
    Symtab = 0x2,
    Dysymtab = 0xB,
    LoadDylib = 0xC,
    IdDylib = 0xD,
    LoadDylinker = 0xE,
    IdDylinker = 0xF,
    ReExportDylib = 0x8000001F,
    LoadUpwardDylib = 0x80000023,
    LazyLoadDylib = 0x20,
    LoadWeakDylib = 0x80000018,
    Segment64 = 0x19,
    Rpath = 0x8000001C,
    Main = 0x80000028,
    DataInCode = 0x29,
    SourceVersion = 0x2A,
    DyldInfo = 0x22,
    DyldInfoOnly = 0x22 | 0x80000000u,
    BuildVersion = 0x32,
    DyldExportsTrie = 0x33 | 0x80000000u,
    DyldChainedFixups = 0x34 | 0x80000000u,
    FilesetEntry = 0x35 | 0x80000000u,
    VersionMinMacOSX = 0x24,
    VersionMinIPhoneOS = 0x25,
    VersionMinTvOS = 0x2F,
    VersionMinWatchOS = 0x30,
    CodeSignature = 0x1D,
    SegmentSplitInfo = 0x1E,
    FunctionStarts = 0x26,
    DylibCodeSignDrs = 0x2B,
    EncryptionInfo = 0x21,
    EncryptionInfo64 = 0x2C
}

public enum MachOPlatform : uint
{
    MacOS = 1,
    IPhoneOS = 2,
    TvOS = 3,
    WatchOS = 4,
    BridgeOS = 5,
    MacCatalyst = 6,
    IPhoneSimulator = 7,
    TvOSSimulator = 8,
    WatchOSSimulator = 9,
    DriverKit = 10
}
