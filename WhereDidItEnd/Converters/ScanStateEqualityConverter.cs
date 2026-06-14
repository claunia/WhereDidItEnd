using System.Globalization;
using Avalonia.Data.Converters;
using WhereDidItEnd.Models;

namespace WhereDidItEnd.Converters;

public class ScanStateEqualityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if(value is ScanState state && parameter is string target) return state.ToString() == target;

        return false;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotImplementedException();
}