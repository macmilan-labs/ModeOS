using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Data;
using ModeOS.Models;

namespace ModeOS.Converters
{
    /// <summary>
    /// XAML binding adapter: converts a mode's Actions list into a one-line
    /// summary string. Used on mode cards and the active-mode banner.
    /// </summary>
    public class ActionsSummaryConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is List<ModeAction> actions)
                return ActionDescriptionHelper.Summarize(actions);

            return "No actions configured";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
