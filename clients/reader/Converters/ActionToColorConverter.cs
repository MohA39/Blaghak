using Avalonia.Data.Converters;
using Avalonia.Media;
using reader.API.Types;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace reader.Converters
{
    public class ActionToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is ActionType action)
            {
                return action switch
                {
                    ActionType.Status => Brushes.ForestGreen,
                    ActionType.Priority => Brushes.DarkOrange,
                    ActionType.Department => Brushes.SteelBlue,
                    ActionType.Category => Brushes.MediumPurple,
                    _ => Brushes.Gray
                };
            }
            return Brushes.Gray;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
