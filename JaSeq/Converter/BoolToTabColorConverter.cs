using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace JaSeq.Converter
{
    public class BoolToTabColorConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            //return new Avalonia.Data.BindingNotification(value);
            if (value is bool && (bool)value == true)
            {
                return new SolidColorBrush(Colors.SkyBlue);
            }
            else
            {
                return new SolidColorBrush(Colors.White);
            }
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return new Avalonia.Data.BindingNotification(value);
        }
    }
}
