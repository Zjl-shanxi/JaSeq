using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace JaSeq.Converter
{
    internal class BooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            //return new Avalonia.Data.BindingNotification(value);
            if (value is bool && (bool)value == true)
            {
                return new SolidColorBrush(Colors.LightGreen);
            }
            else
            {
                return new SolidColorBrush(Colors.LightGreen);
            }
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return new Avalonia.Data.BindingNotification(value);
        }
    }
}
