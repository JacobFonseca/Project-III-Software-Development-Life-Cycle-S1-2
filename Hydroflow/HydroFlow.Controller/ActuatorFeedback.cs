using System;

namespace HydroFlow.Controller;

// HF-109: Plain-language feedback for actuator controls.
public static class ActuatorFeedback
{
    public static string GetPowerFeedback(
        string deviceId,
        string deviceName,
        bool isOn)
    {
        string state = isOn ? "ON" : "OFF";

        return deviceId switch
        {
            "FAN-01" =>
                $"Exhaust fan switched {state}.",

            "VLV-01" =>
                $"Water valve {(isOn ? "opened" : "closed")}.",

            "PHP-01" =>
                $"pH dosing pump switched {state}.",

            "NUT-01" =>
                $"Nutrient pump switched {state}.",

            "LED-01" =>
                $"LED lights switched {state}.",

            _ =>
                $"{deviceName} switched {state}."
        };
    }

    public static string GetIntensityFeedback(
        double setting,
        bool isOn)
    {
        return $"LED intensity set to {setting:0.##}%. " +
               $"Lights are {(isOn ? "ON" : "OFF")}.";
    }

    public static string GetColorFeedback(string color)
    {
        return $"LED colour changed to {color}.";
    }

    public static bool IsValidIntensity(double setting)
    {
        return double.IsFinite(setting)
            && setting >= 0
            && setting <= 100;
    }
}