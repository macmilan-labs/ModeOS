using System;
using System.Globalization;
using System.Windows.Data;

namespace ModeOS.Converters
{
    /// <summary>Formats an action count cleanly ("1 Action" vs "0 Actions" / "3 Actions").</summary>
    public class ActionCountConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var count = value is int n ? n : 0;
            return count == 1 ? "1 Action" : $"{count} Actions";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
