
using System;
using System.Linq;
using System.Globalization;
using System.IO;

namespace HydroFlow.Core;

public static class AppSettings
{
    public const double DefaultPollingSeconds = 1;
    public const double MinPollingSeconds = 0.2;
    public const double MaxPollingSeconds = 2;

    // HF-12: Default nutrient dosing cooldown.
    public const double DefaultNutrientCooldownSeconds = 30;

    public static double ReadPollingSeconds(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                string? first = File.ReadLines(path)
                    .FirstOrDefault()?.Trim();

                if (double.TryParse(
                    first,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double s)
                    && s >= MinPollingSeconds
                    && s <= MaxPollingSeconds)
                {
                    return s;
                }
            }
        }
        catch (IOException) { }

        return DefaultPollingSeconds;
    }

    // HF-12: Read the configurable nutrient dosing cooldown.
    public static double ReadNutrientCooldownSeconds(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                foreach (string line in File.ReadLines(path))
                {
                    string[] parts = line.Split('=', 2);

                    if (parts.Length != 2)
                        continue;

                    if (!parts[0].Trim().Equals(
                        "NutrientCooldownSeconds",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (double.TryParse(
                        parts[1].Trim(),
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out double seconds)
                        && double.IsFinite(seconds)
                        && seconds > 0
                        && seconds < TimeSpan.MaxValue.TotalSeconds)
                    {
                        return seconds;
                    }
                }
            }
        }
        catch (IOException) { }

        return DefaultNutrientCooldownSeconds;
    }
}
