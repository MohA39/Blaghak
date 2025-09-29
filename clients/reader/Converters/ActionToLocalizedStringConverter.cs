using Avalonia.Data.Converters;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using reader.API.Types;
using reader.Lang;

namespace reader.Converters
{
    public class ActionToLocalizedStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is ActionType action)
            {
                switch (action)
                {
                    case ActionType.Status:
                        return Resources.Action_Status;
                    case ActionType.Priority:
                        return Resources.Action_Priority;
                    case ActionType.Category:
                        return Resources.Action_Category;
                    case ActionType.Department:
                        return Resources.Action_Department;
                    default:
                        return action.ToString();
                }
            }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
