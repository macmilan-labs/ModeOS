using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ModeOS.Converters
{
    /// <summary>True -&gt; Collapsed, False -&gt; Visible. Used to hide "Delete Mode" when creating a new mode.</summary>
    public class InverseBoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var flag = value is bool b && b;
            return flag ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
