using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Sms.Debugger.Converters;

public sealed class NumberConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is int number
        ? number.ToString(parameter as string ?? "x2", CultureInfo.InvariantCulture)
        : DependencyProperty.UnsetValue;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string text)
        {
            var digits = text.AsSpan().Trim();
            if (digits.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                digits = digits[2..];
            }
            if (int.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var number))
            {
                return number;
            }
        }
        return DependencyProperty.UnsetValue;
    }
}
