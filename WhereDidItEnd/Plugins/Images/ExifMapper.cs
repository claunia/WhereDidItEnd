using System.Globalization;
using System.Text;
using ImageMagick;
using WhereDidItEnd.Database;
using WhereDidItEnd.Database.Models;
using ColorSpaceDatabase = WhereDidItEnd.Database.ColorSpace;

namespace WhereDidItEnd.Plugins.Images;

internal static class ExifMapper
{
    private const string ExifDateTimeFormat = "yyyy:MM:dd HH:mm:ss";

    internal static EXIF? BuildExif(IExifProfile? profile)
    {
        if(profile == null) return null;

        var exif        = new EXIF();
        var anyFieldSet = false;

        if(GetStringValue(profile, ExifTag.Artist) is {} author)
        {
            exif.Author = author;
            anyFieldSet = true;
        }

        if(GetStringValue(profile, ExifTag.Make) is {} make)
        {
            exif.CameraManufacturer = make;
            anyFieldSet             = true;
        }

        if(GetStringValue(profile, ExifTag.Model) is {} model)
        {
            exif.CameraModel = model;
            anyFieldSet      = true;
        }

        string? comments = GetUserCommentAsString(profile) ?? GetImageDescriptionAsString(profile);

        if(comments is not null)
        {
            exif.Comments = comments;
            anyFieldSet   = true;
        }

        if(GetDateTime(profile) is {} creationDate)
        {
            exif.CreationDate = creationDate;
            anyFieldSet       = true;
        }

        if(GetExifVersionAsString(profile) is {} exifVersion)
        {
            exif.ExifVersion = exifVersion;
            anyFieldSet      = true;
        }

        if(GetStringValue(profile, ExifTag.Software) is {} software)
        {
            exif.SoftwareUsed = software;
            anyFieldSet       = true;
        }

        if(GetStringValue(profile, ExifTag.LensModel) is {} lens)
        {
            exif.Lens   = lens;
            anyFieldSet = true;
        }

        if(GetRationalAsDouble(profile, ExifTag.ApertureValue) is {} aperture)
        {
            exif.Aperture = aperture;
            anyFieldSet   = true;
        }

        if(GetRationalAsDouble(profile, ExifTag.FNumber) is {} fNumber)
        {
            exif.Focal  = fNumber;
            anyFieldSet = true;
        }

        if(GetRationalAsDouble(profile, ExifTag.FocalLength) is {} focalLength)
        {
            exif.FocalLength = focalLength;
            anyFieldSet      = true;
        }

        if(GetUshortAsDouble(profile, ExifTag.FocalLengthIn35mmFilm) is {} focalLengthEquiv)
        {
            exif.FocalLengthEquivalent = focalLengthEquiv;
            anyFieldSet                = true;
        }

        if(GetRationalAsDouble(profile, ExifTag.ExposureTime) is {} exposureTime)
        {
            exif.ExposureTime = exposureTime;
            anyFieldSet       = true;
        }

        if(GetRationalAsDouble(profile, ExifTag.DigitalZoomRatio) is {} digitalZoom)
        {
            exif.DigitalZoomRatio = digitalZoom;
            anyFieldSet           = true;
        }

        if(GetRationalAsDouble(profile, ExifTag.XResolution) is {} hRes)
        {
            exif.HorizontalResolution = hRes;
            anyFieldSet               = true;
        }

        if(GetRationalAsDouble(profile, ExifTag.YResolution) is {} vRes)
        {
            exif.VerticalResolution = vRes;
            anyFieldSet             = true;
        }

        if(GetFirstUshortFromArray(profile, ExifTag.ISOSpeedRatings) is {} iso)
        {
            exif.IsoRating = iso;
            anyFieldSet    = true;
        }

        if(GetEnumValue<ColorSpaceDatabase>(profile, ExifTag.ColorSpace) is {} colorSpace)
        {
            exif.ColorSpace = colorSpace;
            anyFieldSet     = true;
        }

        if(GetEnumValue<Contrast>(profile, ExifTag.Contrast) is {} contrast)
        {
            exif.Contrast = contrast;
            anyFieldSet   = true;
        }

        if(GetEnumValue<ExposureMode>(profile, ExifTag.ExposureMode) is {} expMode)
        {
            exif.ExposureMethod = expMode;
            anyFieldSet         = true;
        }

        if(GetEnumValue<ExposureProgram>(profile, ExifTag.ExposureProgram) is {} expProg)
        {
            exif.ExposureProgram = expProg;
            anyFieldSet          = true;
        }

        if(GetEnumValue<Flash>(profile, ExifTag.Flash) is {} flash)
        {
            exif.Flash  = flash;
            anyFieldSet = true;
        }

        if(GetEnumValue<LightSource>(profile, ExifTag.LightSource) is {} light)
        {
            exif.LightSource = light;
            anyFieldSet      = true;
        }

        if(GetEnumValue<MeteringMode>(profile, ExifTag.MeteringMode) is {} metering)
        {
            exif.MeteringMode = metering;
            anyFieldSet       = true;
        }

        if(GetEnumValue<ResolutionUnit>(profile, ExifTag.ResolutionUnit) is {} resUnit)
        {
            exif.ResolutionUnit = resUnit;
            anyFieldSet         = true;
        }

        if(GetEnumValue<Orientation>(profile, ExifTag.Orientation) is {} orient)
        {
            exif.Orientation = orient;
            anyFieldSet      = true;
        }

        if(GetEnumValue<Saturation>(profile, ExifTag.Saturation) is {} saturation)
        {
            exif.Saturation = saturation;
            anyFieldSet     = true;
        }

        if(GetEnumValue<SceneCaptureType>(profile, ExifTag.SceneCaptureType) is {} scene)
        {
            exif.SceneCaptureType = scene;
            anyFieldSet           = true;
        }

        if(GetEnumValue<SensingMethod>(profile, ExifTag.SensingMethod) is {} sensing)
        {
            exif.SensingMethod = sensing;
            anyFieldSet        = true;
        }

        if(GetEnumValue<Sharpness>(profile, ExifTag.Sharpness) is {} sharpness)
        {
            exif.Sharpness = sharpness;
            anyFieldSet    = true;
        }

        if(GetEnumValue<SubjectDistanceRange>(profile, ExifTag.SubjectDistanceRange) is {} distRange)
        {
            exif.SubjectDistanceRange = distRange;
            anyFieldSet               = true;
        }

        if(GetEnumValue<WhiteBalance>(profile, ExifTag.WhiteBalance) is {} wb)
        {
            exif.WhiteBalance = wb;
            anyFieldSet       = true;
        }

        return anyFieldSet ? exif : null;
    }

    private static string? GetStringValue(IExifProfile profile, ExifTag<string> tag)
    {
        IExifValue<string>? value = profile.GetValue(tag);

        return value?.Value;
    }

    private static double? GetRationalAsDouble(IExifProfile profile, ExifTag<Rational> tag)
    {
        IExifValue<Rational>? value = profile.GetValue(tag);

        return value?.Value.ToDouble();
    }

    private static double? GetUshortAsDouble(IExifProfile profile, ExifTag<ushort> tag)
    {
        IExifValue<ushort>? value = profile.GetValue(tag);

        return value is not null ? (double)value.Value : null;
    }

    private static ushort? GetFirstUshortFromArray(IExifProfile profile, ExifTag<ushort[]> tag)
    {
        IExifValue<ushort[]>? value = profile.GetValue(tag);

        return value?.Value.FirstOrDefault();
    }

    private static string? GetUserCommentAsString(IExifProfile profile)
    {
        IExifValue<byte[]>? value = profile.GetValue(ExifTag.UserComment);

        if(value?.Value == null) return null;
        string result = Encoding.UTF8.GetString(value.Value);

        return result.TrimEnd('\0');
    }

    private static string? GetImageDescriptionAsString(IExifProfile profile)
    {
        IExifValue<string>? value = profile.GetValue(ExifTag.ImageDescription);

        return value?.Value;
    }

    private static string? GetExifVersionAsString(IExifProfile profile)
    {
        IExifValue<byte[]>? value = profile.GetValue(ExifTag.ExifVersion);

        return value?.Value != null ? Encoding.UTF8.GetString(value.Value) : null;
    }

    private static TEnum? GetEnumValue<TEnum>(IExifProfile profile, ExifTag<ushort> tag) where TEnum : struct, Enum
    {
        IExifValue<ushort>? value = profile.GetValue(tag);

        if(value?.Value is {} v && Enum.TryParse(v.ToString(), out TEnum enumVal)) return enumVal;

        return null;
    }

    private static DateTime? GetDateTime(IExifProfile profile)
    {
        string? dtStr = GetStringValue(profile, ExifTag.DateTimeDigitized) ??
                        GetStringValue(profile, ExifTag.DateTime) ?? GetStringValue(profile, ExifTag.DateTimeOriginal);

        if(dtStr != null &&
           DateTime.TryParseExact(dtStr,
                                  ExifDateTimeFormat,
                                  CultureInfo.InvariantCulture,
                                  DateTimeStyles.None,
                                  out DateTime dt))
            return dt;

        return null;
    }
}