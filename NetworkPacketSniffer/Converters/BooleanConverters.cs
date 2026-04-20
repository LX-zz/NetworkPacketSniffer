using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace NetworkPacketSniffer.Converters
{
    public class InverseBooleanConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
                return !boolValue;
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
                return !boolValue;
            return false;
        }
    }

    public class BooleanToTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue && parameter is string text)
            {
                var parts = text.Split('|');
                return boolValue ? parts[0] : parts[1];
            }
            return "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BooleanToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue && parameter is string colors)
            {
                var parts = colors.Split('|');
                var colorHex = boolValue ? parts[0] : parts[1];
                var color = (Color)ColorConverter.ConvertFromString(colorHex);
                return new SolidColorBrush(color);
            }
            return new SolidColorBrush(Colors.Gray);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public static class BooleanConverters
    {
        public static InverseBooleanConverter Inverse { get; } = new InverseBooleanConverter();
        public static BooleanToTextConverter ToText { get; } = new BooleanToTextConverter();
        public static BooleanToBrushConverter ToBrush { get; } = new BooleanToBrushConverter();
    }
}