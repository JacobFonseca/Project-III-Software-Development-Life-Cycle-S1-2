using System;
using System.Globalization;
using System.Windows.Data;
using HydroFlow.Controller;

namespace HydroFlow.UI
{
    public class ThresholdTooltipConverter : IValueConverter
    {
        public object Convert(
            object value,
            Type targetType,
            object parameter,
            CultureInfo culture)
        {
            if (value is string deviceId)
            {
                return SensorThresholds.GetDescription(deviceId);
            }

            return "No thresholds configured.";
        }

        public object ConvertBack(
            object value,
            Type targetType,
            object parameter,
            CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}