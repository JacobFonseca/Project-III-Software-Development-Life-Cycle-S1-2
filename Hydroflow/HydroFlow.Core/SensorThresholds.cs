using HydroFlow.Core;

namespace HydroFlow.Controller
{
    public static class SensorThresholds
    {
        // pH thresholds.
        public const double PhAlarmLow = 5.5;
        public const double PhAlarmHigh = 7.0;
        public const double PhWarningLow = 5.8;
        public const double PhWarningHigh = 6.5;

        // Water temperature thresholds.
        public const double WaterTempAlarmLow = 15;
        public const double WaterTempAlarmHigh = 27;
        public const double WaterTempWarningHigh = 25;

        // Water level thresholds.
        public const double WaterLevelAlarm = 30;
        public const double WaterLevelWarning = 40;

        // Humidity thresholds.
        public const double HumidityAlarm = 75;
        public const double HumidityWarning = 70;

        // Air temperature thresholds.
        public const double AirTempAlarm = 28;
        public const double AirTempWarning = 26;

        // Nutrient EC thresholds.
        public const double EcAlarmLow = 1.0;
        public const double EcAlarmHigh = 2.6;
        public const double EcWarningLow = 1.5;
        public const double EcWarningHigh = 2.2;

        // Returns the threshold description for a device tooltip.
        public static string GetDescription(string deviceId)
        {
            return deviceId switch
            {
                "PH-01" =>
                    $"pH Thresholds\n" +
                    $"Warning: Below {PhWarningLow} or above {PhWarningHigh}\n" +
                    $"Alarm: Below {PhAlarmLow} or above {PhAlarmHigh}",

                "WT-01" =>
                    $"Water Temperature Thresholds\n" +
                    $"Warning: Above {WaterTempWarningHigh} °C\n" +
                    $"Alarm: Below {WaterTempAlarmLow} °C or above {WaterTempAlarmHigh} °C",

                "WL-01" =>
                    $"Water Level Thresholds\n" +
                    $"Warning: Below {WaterLevelWarning}%\n" +
                    $"Alarm: Below {WaterLevelAlarm}%",

                "HUM-01" =>
                    $"Humidity Thresholds\n" +
                    $"Warning: Above {HumidityWarning}%\n" +
                    $"Alarm: Above {HumidityAlarm}%",

                "AIR-01" =>
                    $"Air Temperature Thresholds\n" +
                    $"Warning: Above {AirTempWarning} °C\n" +
                    $"Alarm: Above {AirTempAlarm} °C",

                "EC-01" =>
                    $"Nutrient EC Thresholds\n" +
                    $"Warning: Below {EcWarningLow} or above {EcWarningHigh}\n" +
                    $"Alarm: Below {EcAlarmLow} or above {EcAlarmHigh}",

                "PAR-01" =>
                    "PAR Light\nNo thresholds configured.",

                _ => "No warning or alarm thresholds configured."
            };
        }
    }
}