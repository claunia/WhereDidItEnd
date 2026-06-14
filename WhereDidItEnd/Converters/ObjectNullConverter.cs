using System.Globalization;
using Avalonia.Data.Converters;

namespace WhereDidItEnd.Converters;

public class ObjectNullConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value != null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotImplementedException();
}