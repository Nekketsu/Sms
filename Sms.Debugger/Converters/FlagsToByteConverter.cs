using System.Globalization;
using System.Windows;
using System.Windows.Data;
using Sms.Cpu;

namespace Sms.Debugger.Converters;

public sealed class FlagsToByteConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        Registers.Flags flags => (byte)flags,
        byte flags => flags, // FShadow is stored as a byte in the CPU core.
        _ => DependencyProperty.UnsetValue
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}
