using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace AlbionDataAvalonia.Converters;

public class CurrencyFormatConverter : IValueConverter
{
    public static readonly CurrencyFormatConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value == null) return "0";

        double number;
        try
        {
            number = System.Convert.ToDouble(value, CultureInfo.InvariantCulture);
        }
        catch
        {
            return value.ToString();
        }

        var param = parameter as string;

        if (param == "Compact")
        {
            return FormatCompact(number);
        }

        if (param == "Signed")
        {
            var prefix = number > 0 ? "+" : "";
            return $"{prefix}{number:N0}";
        }

        if (param == "SignedCompact")
        {
            var prefix = number > 0 ? "+" : "";
            return $"{prefix}{FormatCompact(number)}";
        }

        return $"{number:N0}";
    }

    private static string FormatCompact(double value)
    {
        var abs = Math.Abs(value);
        var sign = value < 0 ? "-" : "";

        if (abs >= 1_000_000_000)
            return $"{sign}{abs / 1_000_000_000.0:0.##}B";
        if (abs >= 1_000_000)
            return $"{sign}{abs / 1_000_000.0:0.##}M";
        if (abs >= 1_000)
            return $"{sign}{abs / 1_000.0:0.#}K";

        return $"{sign}{abs:0}";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
