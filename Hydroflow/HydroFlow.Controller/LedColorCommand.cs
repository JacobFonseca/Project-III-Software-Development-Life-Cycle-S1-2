/*
 * File: LedColorCommand.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-103
 *
 * Changes the LED colour through the same executor as other controls.
 */

using HydroFlow.Core;
using HydroFlow.Devices;

namespace HydroFlow.Controller;

public sealed class LedColorCommand : ICommand
{
    private readonly LEDLightController _light;
    private readonly LedColor _color;

    public LedColorCommand(LEDLightController light, LedColor color)
    {
        _light = light ?? throw new ArgumentNullException(nameof(light));
        _color = color;
    }

    public string DeviceId => _light.DeviceId;
    public string Description => $"{DeviceId} colour set to {_color}";

    // Validation happens before CommandInvoker saves or publishes the command.
    public void Execute() => _light.SetColor(_color);
}
