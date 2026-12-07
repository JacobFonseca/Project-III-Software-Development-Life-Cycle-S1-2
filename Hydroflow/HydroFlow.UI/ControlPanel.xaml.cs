
using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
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

    // The same panel is moved between the overview and full Controls tab.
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
            PanelRoot.Margin = new Thickness(value ? 10 : 15);
            ActuatorGrid.RowHeight = value ? 40 : 56;
            ActuatorGrid.ColumnHeaderHeight = value ? 30 : 38;
            CommandMessage.FontSize = value ? 11 : 13;
        }
    }

    private void LedSettingsButton_Click(
        object sender, RoutedEventArgs e) =>
        AdvancedControlsRequested?.Invoke();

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
            : $"Requested setting: {_light.Setting:0.##}% | {(_light.IsOn ? "ON" : "OFF")}";

        LedFeedbackText.Text = _light is null
            ? "Feedback unavailable"
            : $"Simulated feedback: {_light.GetPacket().Value:0.##}%";
    }

    // HF-10: Display requested pH dosing and simulated feedback.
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

    // HF-10: Validate and convert the selected dosing direction.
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
            CommandMessage.Text =
                "Enter a valid positive pH dosing rate.";

            PhDosingInput.Focus();

            return false;
        }

        // Positive = base dosing; negative = acid dosing.
        setting = PhDosingDirection.SelectedIndex == 1
            ? -rate
            : rate;

        return true;
    }

    // HF-10: Apply manual dosing settings using the Command pattern.
    private void ApplyPhDosing_Click(
    object sender, RoutedEventArgs e)
    {
        if (_controlService is null || _phPump is null)
            return;

        if (!TryGetPhSetting(out double setting))
            return;

        try
        {
            CommandMessage.Text = _controlService.Set(
                _phPump.DeviceId,
                _phPump.IsOn,
                setting);

            ActuatorGrid.Items.Refresh();
            UpdatePhDosing();
        }
        catch (ArgumentException ex)
        {
            CommandMessage.Text = ex.Message;
        }
    }

    private void ApplyIntensity_Click(
        object sender, RoutedEventArgs e)
    {
        if (_controlService is null || _light is null)
            return;

        if (!double.TryParse(
                LedIntensityInput.Text,
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out double setting)
            || !double.IsFinite(setting)
            || setting < 0
            || setting > 100)
        {
            CommandMessage.Text =
                "Enter an LED intensity from 0 to 100 percent.";

            LedIntensityInput.Focus();

            return;
        }

        try
        {
            CommandMessage.Text = _controlService.Set(
                _light.DeviceId,
                _light.IsOn,
                setting);

            UpdateLedColor();
        }
        catch (ArgumentException ex)
        {
            CommandMessage.Text = ex.Message;
        }
    }

    private void ApplyColor_Click(
        object sender, RoutedEventArgs e)
    {
        if (_controlService is null || _light is null)
            return;

        try
        {
            var color = LedColorChoice.SelectedIndex == 1
                ? LedColor.White
                : LedColor.Green;

            CommandMessage.Text = _controlService.SetLedColor(
                _light.DeviceId,
                color);

            UpdateLedColor();
        }
        catch (ArgumentException ex)
        {
            CommandMessage.Text = ex.Message;
        }
    }

    private void PowerSwitch_Click(
        object sender, RoutedEventArgs e)
    {
        // Always use the device's real state.
        if (sender is Button { DataContext: Actuator actuator })
            ExecuteCommand(sender, !actuator.IsOn);
    }

    private void ExecuteCommand(object sender, bool on)
    {
        if (_controlService is null)
            return;

        if (sender is not Button button ||
            button.DataContext is not Actuator actuator)
            return;

        try
        {
            if (on && actuator.DeviceId == "PHP-01")
            {
                // HF-10: Use the selected pH dosing direction and rate.
                if (!TryGetPhSetting(out double phSetting))
                    return;

                CommandMessage.Text = _controlService.Set(
                    actuator.DeviceId,
                    true,
                    phSetting);
            }
            else if (on && actuator is LEDLightController)
            {
                if (!double.TryParse(
                        LedIntensityInput.Text,
                        NumberStyles.Float,
                        CultureInfo.CurrentCulture,
                        out double setting)
                    || !double.IsFinite(setting)
                    || setting < 0
                    || setting > 100)
                {
                    CommandMessage.Text =
                        "Enter an LED intensity from 0 to 100 percent.";

                    LedIntensityInput.Focus();

                    return;
                }

                CommandMessage.Text = _controlService.Set(
                    actuator.DeviceId,
                    true,
                    setting);
            }
            else
            {
                CommandMessage.Text = _controlService.Set(
                    actuator.DeviceId,
                    on);
            }

            ActuatorGrid.Items.Refresh();

            UpdateLedColor();
            UpdatePhDosing();
        }
        catch (ArgumentException ex)
        {
            CommandMessage.Text = ex.Message;
        }
    }
}
