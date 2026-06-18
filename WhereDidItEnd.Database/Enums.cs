using System.ComponentModel.DataAnnotations;

namespace WhereDidItEnd.Database;

public enum VolumeType
{
    Unknown    = 0,
    Floppy     = 1,
    HardDrive  = 2,
    SSD        = 3,
    Network    = 4,
    FlashDrive = 5,
    Tape       = 6,
    Optical    = 7
}

public enum SearchTextState
{
    Unknown          = 0,
    SkippedBySetting = 1,
    Stored           = 2,
    NotSupported     = 3,
    Failed           = 4
}

public enum ColorSpace : ushort
{
    [Display(Name = "sRGB")]
    Srgb = 1,
    [Display(Name = "Adobe RGB")]
    AdobeRgb = 2,
    [Display(Name = "Wide Gamut RGB")]
    WideGamutRgb = 4093,
    [Display(Name = "ICC Profile")]
    IccProfile = 65534,
    [Display(Name = "Uncalibrated")]
    Uncalibrated = 65535
}

public enum Contrast : ushort
{
    Normal = 0,
    Low    = 1,
    High   = 2
}

public enum ExposureMode : ushort
{
    Auto   = 0,
    Manual = 1,
    [Display(Name = "Auto bracket")]
    AutoBracket = 2
}

public enum ExposureProgram : ushort
{
    [Display(Name = "Not Defined")]
    Undefined = 0,
    [Display(Name = "Manual")]
    Manual = 1,
    [Display(Name = "Program AE")]
    ProgramAe = 2,
    [Display(Name = "Aperture-priority AE")]
    ApAe = 3,
    [Display(Name = "Shutter speed priority AE")]
    ShutterAe = 4,
    [Display(Name = "Creative (Slow speed)")]
    Creative = 5,
    [Display(Name = "Action (High speed)")]
    Action = 6,
    [Display(Name = "Portrait")]
    Portrait = 7,
    [Display(Name = "Landscape")]
    Landscape = 8,
    [Display(Name = "Bulb")]
    Bulb = 9
}

public enum Flash : ushort
{
    [Display(Name = "No Flash")]
    None = 0,
    [Display(Name = "Fired")]
    Fired = 1,
    [Display(Name = "Fired, Return not detected")]
    FiredNoReturn = 5,
    [Display(Name = "Fired, Return detected")]
    FiredReturn = 7,
    [Display(Name = "On, Did not fire")]
    OnDidNotFire = 8,
    [Display(Name = "On, Fired")]
    OnFired = 9,
    [Display(Name = "On, Return not detected")]
    OnNoReturn = 13,
    [Display(Name = "On, Return detected")]
    OnReturn = 15,
    [Display(Name = "Off, Did not fire")]
    OffDidNotFire = 16,
    [Display(Name = "Off, Did not fire, Return not detected")]
    OffDidNotFireNoReturn = 20,
    [Display(Name = "Auto, Did not fire")]
    AutoDidNotFire = 24,
    [Display(Name = "Auto, Fired")]
    AutoFired = 25,
    [Display(Name = "Auto, Fired, Return not detected")]
    AutoFiredNoReturn = 29,
    [Display(Name = "Auto, Fired, Return detected")]
    AutoFiredReturn = 31,
    [Display(Name = "No flash function")]
    NoFlash = 32,
    [Display(Name = "Off, No flash function")]
    OffNoFlash = 48,
    [Display(Name = "Fired, Red-eye reduction")]
    FiredRedEye = 65,
    [Display(Name = "Fired, Red-eye reduction, Return not detected")]
    FiredRedEyeNoReturn = 69,
    [Display(Name = "Fired, Red-eye reduction, Return detected")]
    FiredRedEyeReturn = 71,
    [Display(Name = "On, Red-eye reduction")]
    OnRedEye = 73,
    [Display(Name = "On, Red-eye reduction, Return not detected")]
    OnRedEyeNoReturn = 77,
    [Display(Name = "On, Red-eye reduction, Return detected")]
    OnRedEyeReturn = 79,
    [Display(Name = "Off, Red-eye reduction")]
    OffRedEye = 80,
    [Display(Name = "Auto, Did not fire, Red-eye reduction")]
    AutoNotFireRedEye = 88,
    [Display(Name = "Auto, Fired, Red-eye reduction")]
    AutoFiredRedEye = 89,
    [Display(Name = "Auto, Fired, Red-eye reduction, Return not detected")]
    AutoFiredRedEyeNoReturn = 93,
    [Display(Name = "Auto, Fired, Red-eye reduction, Return detected")]
    AutoFiredRedEyeReturn = 95
}

public enum LightSource : ushort
{
    [Display(Name = "Unknown")]
    Unknown = 0,
    [Display(Name = "Daylight")]
    Daylight = 1,
    [Display(Name = "Fluorescent")]
    Fluorescent = 2,
    [Display(Name = "Tungsten (Incandescent)")]
    Incandescent = 3,
    [Display(Name = "Flash")]
    Flash = 4,
    [Display(Name = "Fine Weather")]
    FineWeather = 9,
    [Display(Name = "Cloudy")]
    Cloudy = 10,
    [Display(Name = "Shade")]
    Shade = 11,
    [Display(Name = "Daylight Fluorescent")]
    DaylightFluorescent = 12,
    [Display(Name = "Day White Fluorescent")]
    DayWhiteFluorescent = 13,
    [Display(Name = "Cool White Fluorescent")]
    CoolWhiteFluorescent = 14,
    [Display(Name = "White Fluorescent")]
    WhiteFluorescent = 15,
    [Display(Name = "Warm White Fluorescent")]
    WarmWhiteFluorescent = 16,
    [Display(Name = "Standard Light A")]
    StandardLightA = 17,
    [Display(Name = "Standard Light B")]
    StandardLightB = 18,
    [Display(Name = "Standard Light C")]
    StandardLightC = 19,
    [Display(Name = "D55")]
    D55 = 20,
    [Display(Name = "D65")]
    D65 = 21,
    [Display(Name = "D75")]
    D75 = 22,
    [Display(Name = "D50")]
    D50 = 23,
    [Display(Name = "ISO Studio Tungsten")]
    ISOStudioTungsten = 24,
    [Display(Name = "Other")]
    Other = 255
}

public enum MeteringMode : ushort
{
    [Display(Name = "Unknown")]
    Unknown = 0,
    [Display(Name = "Average")]
    Average = 1,
    [Display(Name = "Center-weighted average")]
    CenterWeightedAverage = 2,
    [Display(Name = "Spot")]
    Spot = 3,
    [Display(Name = "Multi-spot")]
    MultiSpot = 4,
    [Display(Name = "Multi-segment")]
    MultiSegment = 5,
    [Display(Name = "Partial")]
    Partial = 6,
    [Display(Name = "Other")]
    Other = 255
}

public enum Orientation : ushort
{
    [Display(Name = "Horizontal (normal)")]
    Horizontal = 1,
    [Display(Name = "Mirror horizontal")]
    MirrorHorizontal = 2,
    [Display(Name = "Rotate 180")]
    Rotate180 = 3,
    [Display(Name = "Mirror vertical")]
    MirrorVertical = 4,
    [Display(Name = "Mirror horizontal and rotate 270 CW")]
    MirrorHorizontalAndRotate270CW = 5,
    [Display(Name = "Rotate 90 CW")]
    Rotate90CW = 6,
    [Display(Name = "Mirror horizontal and rotate 90 CW")]
    MirrorHorizontalAndRotate90CW = 7,
    [Display(Name = "Rotate 270 CW")]
    Rotate270CW = 8
}

public enum ResolutionUnit : ushort
{
    None        = 1,
    Inches      = 2,
    Centimeters = 3
}

public enum Saturation : ushort
{
    Normal = 0,
    Low    = 1,
    High   = 2
}

public enum SceneCaptureType : ushort
{
    Standard  = 0,
    Landscape = 1,
    Portrait  = 2,
    Night     = 3
}

public enum SensingMethod : ushort
{
    [Display(Name = "Unknown")]
    Unknown = 0,
    [Display(Name = "Not defined")]
    Undefined = 1,
    [Display(Name = "One-chip color area")]
    OneChipColorArea = 2,
    [Display(Name = "Two-chip color area")]
    TwoChipColorArea = 3,
    [Display(Name = "Three-chip color area")]
    ThreeChipColorArea = 4,
    [Display(Name = "Color sequential area")]
    ColorSequentialArea = 5,
    [Display(Name = "Trilinear")]
    Trilinear = 7,
    [Display(Name = "Color sequential linear")]
    ColorSequentialLinear = 8
}

public enum SubjectDistanceRange : ushort
{
    Unknown = 0,
    Macro   = 1,
    Close   = 2,
    Distant = 3
}

public enum WhiteBalance : ushort
{
    Auto   = 0,
    Manual = 1
}

public enum Sharpness : ushort
{
    Normal = 0,
    Low    = 1,
    High   = 2
}
