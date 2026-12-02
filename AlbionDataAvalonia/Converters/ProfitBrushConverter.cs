using Avalonia.Data.Converters;
using Avalonia.Media;
using System;
using System.Globalization;

namespace AlbionDataAvalonia.Converters;

public class ProfitBrushConverter : IValueConverter
{
    private static readonly IBrush ProfitBrush = new SolidColorBrush(Color.Parse("#10B981"));
    private static readonly IBrush LossBrush = new SolidColorBrush(Color.Parse("#EF4444"));
    private static readonly IBrush NeutralBrush = new SolidColorBrush(Color.Parse("#A1A1AA"));

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value == null)
        {
            return NeutralBrush;
        }

        try
        {
            var number = System.Convert.ToDouble(value, CultureInfo.InvariantCulture);
            if (number > 0)
            {
                return ProfitBrush;
            }

            if (number < 0)
            {
                return LossBrush;
            }
        }
        catch
        {
            return NeutralBrush;
        }

        return NeutralBrush;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
