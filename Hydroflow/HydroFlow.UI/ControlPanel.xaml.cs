
using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HydroFlow.Core;
using HydroFlow.Devices;
using HydroFlow.Controller;

namespace HydroFlow.UI;

public partial class ControlPanel : UserControl
{
    private ActuatorControlService? _controlService;
    private LEDLightController? _light;
    private Actuator? _phPump;
    private bool _isCompact;

    public event Action? AdvancedControlsRequested;

    // The same panel is moved between the overview
    // and full Controls tab.
    public bool IsCompact
    {
        get => _isCompact;
        set
        {
            _isCompact = value;

            var advanced = value
                ? Visibility.Collapsed
                : Visibility.Visible;

            ControlInstructions.Visibility = advanced;
            LedIntensityGroup.Visibility = advanced;
            LedColorGroup.Visibility = advanced;
            PhDosingGroup.Visibility = advanced;

            RequestedSettingColumn.Visibility = advanced;
            UnitColumn.Visibility = advanced;

            LedSettingsButton.Visibility = value
                ? Visibility.Visible
                : Visibility.Collapsed;

            LedSettingsButton.Content = "Device settings";

            PanelTitle.Text = value
                ? "Actuator controls"
                : "Device controls";

            PanelTitle.FontSize = value ? 17 : 20;

            PanelRoot.Margin =
                new Thickness(value ? 10 : 15);

            // HF-109: Larger controls and improved spacing.
            ActuatorGrid.RowHeight = value ? 46 : 60;
            ActuatorGrid.ColumnHeaderHeight = value ? 32 : 38;

            CommandMessage.FontSize = value ? 12 : 14;
        }
    }

    private void LedSettingsButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        AdvancedControlsRequested?.Invoke();
    }

    public ControlPanel()
    {
        InitializeComponent();
    }

    public void Initialize(Simulation simulation)
    {
        ArgumentNullException.ThrowIfNull(simulation);

        if (_controlService != null)
            return;

        _controlService = new ActuatorControlService(
            simulation.Actuators,
            simulation.Bus);

        _light = simulation.Actuators
            .OfType<LEDLightController>()
            .SingleOrDefault();

        // HF-10: Retrieve the pH dosing pump.
        _phPump = simulation.Actuators
            .SingleOrDefault(a => a.DeviceId == "PHP-01");

        UpdateLedColor();
        UpdatePhDosing();

        ActuatorGrid.ItemsSource = simulation.Actuators;

        simulation.Bus.Subscribe(OnPacketReceived);
    }

    private void OnPacketReceived(TelemetryPacket packet)
    {
        if (packet.Type != "Actuator")
            return;

        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.InvokeAsync(
                () => OnPacketReceived(packet));

            return;
        }

        ActuatorGrid.Items.Refresh();

        UpdateLedColor();
        UpdatePhDosing();
    }

    private void UpdateLedColor()
    {
        LedColorText.Text = _light is null
            ? "LED light unavailable"
            : $"Current colour: {_light.Color}";

        LedSettingText.Text = _light is null
            ? "LED light unavailable"
            : $"Requested setting: {_light.Setting:0.##}% | " +
              $"{(_light.IsOn ? "ON" : "OFF")}";

        LedFeedbackText.Text = _light is null
            ? "Feedback unavailable"
            : $"Simulated feedback: {_light.GetPacket().Value:0.##}%";
    }

    // HF-10: Display requested dosing and simulated feedback.
    private void UpdatePhDosing()
    {
        if (_phPump is null)
        {
            PhSettingText.Text = "pH pump unavailable";
            PhFeedbackText.Text = "Feedback unavailable";
            return;
        }

        string direction = _phPump.Setting > 0
            ? "Base"
            : _phPump.Setting < 0
                ? "Acid"
                : "None";

        PhSettingText.Text =
            $"Requested setting: {_phPump.Setting:0.##} mL/min | " +
            $"{direction} | {(_phPump.IsOn ? "ON" : "OFF")}";

        PhFeedbackText.Text =
            $"Simulated feedback: {_phPump.GetPacket().Value:0.##} mL/min";
    }

    // HF-109: Successful action feedback.
    private void ShowSuccess(string message)
    {
        CommandMessage.Text = message;

        CommandMessage.Foreground =
            (Brush)FindResource("AccentBrush");
    }

    // HF-109: Invalid action feedback.
    private void ShowError(string message)
    {
        CommandMessage.Text = message;

        CommandMessage.Foreground =
            (Brush)FindResource("AlarmBrush");
    }

    // HF-10: Validate the pH dosing rate and direction.
    private bool TryGetPhSetting(out double setting)
    {
        setting = 0;

        if (!double.TryParse(
                PhDosingInput.Text,
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out double rate)
            || !double.IsFinite(rate)
            || rate <= 0)
        {
            ShowError(
                "Enter a valid positive pH dosing rate.");

            PhDosingInput.Focus();

            return false;
        }

        // Positive = base; negative = acid.
        setting = PhDosingDirection.SelectedIndex == 1
            ? -rate
            : rate;

        return true;
    }

    // HF-109: Reusable LED intensity validation.
    private bool TryReadLedIntensity(out double setting)
    {
        if (!double.TryParse(
                LedIntensityInput.Text,
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out setting)
            || !ActuatorFeedback.IsValidIntensity(setting))
        {
            ShowError(
                "Enter an LED intensity from 0 to 100 percent.");

            LedIntensityInput.Focus();

            return false;
        }

        return true;
    }

    // HF-109: Plain-language actuator feedback.
    private static string GetPowerFeedback(Actuator actuator)
    {
        return ActuatorFeedback.GetPowerFeedback(
            actuator.DeviceId,
            actuator.Name,
            actuator.IsOn);
    }

    // HF-10: Apply manual pH dosing settings.
    private void ApplyPhDosing_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_controlService is null || _phPump is null)
        {
            ShowError("pH dosing pump is unavailable.");
            return;
        }

        if (!TryGetPhSetting(out double setting))
            return;

        try
        {
            _controlService.Set(
                _phPump.DeviceId,
                _phPump.IsOn,
                setting);

            string direction = _phPump.Setting > 0
                ? "Base"
                : _phPump.Setting < 0
                    ? "Acid"
                    : "None";

            ShowSuccess(
                $"pH dosing set to {Math.Abs(_phPump.Setting):0.##} mL/min " +
                $"({direction}). Pump is " +
                $"{(_phPump.IsOn ? "ON" : "OFF")}.");

            ActuatorGrid.Items.Refresh();
            UpdatePhDosing();
        }
        catch (ArgumentException ex)
        {
            ShowError(ex.Message);
        }
    }

    private void ApplyIntensity_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_controlService is null || _light is null)
        {
            ShowError("LED lights are unavailable.");
            return;
        }

        if (!TryReadLedIntensity(out double setting))
            return;

        try
        {
            _controlService.Set(
                _light.DeviceId,
                _light.IsOn,
                setting);

            ShowSuccess(
                ActuatorFeedback.GetIntensityFeedback(
                    _light.Setting,
                    _light.IsOn));

            ActuatorGrid.Items.Refresh();
            UpdateLedColor();
        }
        catch (ArgumentException ex)
        {
            ShowError(ex.Message);
        }
    }

    private void ApplyColor_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_controlService is null || _light is null)
        {
            ShowError("LED lights are unavailable.");
            return;
        }

        try
        {
            var color = LedColorChoice.SelectedIndex == 1
                ? LedColor.White
                : LedColor.Green;

            _controlService.SetLedColor(
                _light.DeviceId,
                color);

            ShowSuccess(
                ActuatorFeedback.GetColorFeedback(
                    _light.Color.ToString()));

            UpdateLedColor();
        }
        catch (ArgumentException ex)
        {
            ShowError(ex.Message);
        }
    }

    private void PowerSwitch_Click(
        object sender,
        RoutedEventArgs e)
    {
        // Always use the actual actuator state.
        if (sender is Button
            {
                DataContext: Actuator actuator
            })
        {
            ExecuteCommand(sender, !actuator.IsOn);
        }
    }

    private void ExecuteCommand(object sender, bool on)
    {
        if (_controlService is null)
        {
            ShowError("Device controls are unavailable.");
            return;
        }

        if (sender is not Button button ||
            button.DataContext is not Actuator actuator)
        {
            return;
        }

        try
        {
            // HF-10: pH pump uses its own dosing settings.
            if (on && actuator.DeviceId == "PHP-01")
            {
                if (!TryGetPhSetting(out double phSetting))
                    return;

                _controlService.Set(
                    actuator.DeviceId,
                    true,
                    phSetting);
            }

            // LED uses its own intensity settings.
            else if (on && actuator is LEDLightController)
            {
                if (!TryReadLedIntensity(out double setting))
                    return;

                _controlService.Set(
                    actuator.DeviceId,
                    true,
                    setting);
            }

            // All other actuator commands.
            else
            {
                _controlService.Set(
                    actuator.DeviceId,
                    on);
            }

            ActuatorGrid.Items.Refresh();

            UpdateLedColor();
            UpdatePhDosing();

            ShowSuccess(GetPowerFeedback(actuator));
        }
        catch (ArgumentException ex)
        {
            ShowError(ex.Message);
        }
    }
}
