using System.Globalization;
using Avalonia.Data.Converters;
using Humanizer;

namespace WhereDidItEnd.Converters;

public sealed class EnumHumanizeConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if(value is Enum enumValue)
            return enumValue.ToString().Humanize(LetterCasing.Title);

        return value?.ToString()?.Humanize(LetterCasing.Title) ?? string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
