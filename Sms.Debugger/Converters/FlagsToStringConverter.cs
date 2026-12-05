using System.Globalization;
using System.Windows;
using System.Windows.Data;
using Sms.Cpu;

namespace Sms.Debugger.Converters;

public sealed class FlagsToStringConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is byte raw)
        {
            value = (Registers.Flags)raw;
        }
        if (value is not Registers.Flags flags)
        {
            return DependencyProperty.UnsetValue;
        }

        return $"S:{Bit(flags, Registers.Flags.S)},Z:{Bit(flags, Registers.Flags.Z)}"
            + $",5:{((byte)flags >> 5) & 1},H:{Bit(flags, Registers.Flags.H)}"
            + $",3:{((byte)flags >> 3) & 1},P/V:{Bit(flags, Registers.Flags.PV)}"
            + $",N:{Bit(flags, Registers.Flags.N)},C:{Bit(flags, Registers.Flags.C)}";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;

    private static int Bit(Registers.Flags flags, Registers.Flags mask) => (flags & mask) != 0 ? 1 : 0;
}
