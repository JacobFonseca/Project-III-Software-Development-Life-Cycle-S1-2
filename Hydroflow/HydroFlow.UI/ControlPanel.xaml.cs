using System;
using System.Globalization;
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
    private bool _isCompact;
    public event Action? AdvancedControlsRequested;

    // The same panel is moved between the overview and full Controls tab.
    public bool IsCompact
    {
        get => _isCompact;
        set
        {
            _isCompact = value;
            var advanced = value ? Visibility.Collapsed : Visibility.Visible;
            ControlInstructions.Visibility = advanced;
            LedIntensityGroup.Visibility = advanced;
            LedColorGroup.Visibility = advanced;
            RequestedSettingColumn.Visibility = advanced;
            UnitColumn.Visibility = advanced;
            LedSettingsButton.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            PanelTitle.Text = value ? "Actuator controls" : "Device controls";
            PanelTitle.FontSize = value ? 17 : 20;
            PanelRoot.Margin = new Thickness(value ? 10 : 15);
            ActuatorGrid.RowHeight = value ? 40 : 56;
            ActuatorGrid.ColumnHeaderHeight = value ? 30 : 38;
            CommandMessage.FontSize = value ? 11 : 13;
        }
    }

    private void LedSettingsButton_Click(object sender, RoutedEventArgs e) =>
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

        _light = simulation.Actuators.OfType<LEDLightController>().SingleOrDefault();
        UpdateLedColor();
        ActuatorGrid.ItemsSource = simulation.Actuators;

        simulation.Bus.Subscribe(OnPacketReceived);
    }

    private void OnPacketReceived(TelemetryPacket packet)
    {
        if (packet.Type != "Actuator")
            return;

        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.InvokeAsync(() => OnPacketReceived(packet));
            return;
        }

        ActuatorGrid.Items.Refresh();
        UpdateLedColor();
    }

    private void UpdateLedColor()
    {
        LedColorText.Text = _light is null ? "LED light unavailable" : $"Current colour: {_light.Color}";
        LedSettingText.Text = _light is null ? "LED light unavailable" :
            $"Requested setting: {_light.Setting:0.##}% | {(_light.IsOn ? "ON" : "OFF")}";
        LedFeedbackText.Text = _light is null ? "Feedback unavailable" :
            $"Simulated feedback: {_light.GetPacket().Value:0.##}%";
    }

    private void ApplyIntensity_Click(object sender, RoutedEventArgs e)
    {
        if (_controlService is null || _light is null)
            return;

        if (!double.TryParse(LedIntensityInput.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double setting)
            || !double.IsFinite(setting) || setting < 0 || setting > 100)
        {
            CommandMessage.Text = "Enter an LED intensity from 0 to 100 percent.";
            LedIntensityInput.Focus();
            return;
        }

        try
        {
            CommandMessage.Text = _controlService.Set(_light.DeviceId, _light.IsOn, setting);
            UpdateLedColor();
        }
        catch (ArgumentException ex)
        {
            CommandMessage.Text = ex.Message;
        }
    }

    private void ApplyColor_Click(object sender, RoutedEventArgs e)
    {
        if (_controlService is null || _light is null)
            return;

        try
        {
            var color = LedColorChoice.SelectedIndex == 1 ? LedColor.White : LedColor.Green;
            CommandMessage.Text = _controlService.SetLedColor(_light.DeviceId, color);
            UpdateLedColor();
        }
        catch (ArgumentException ex)
        {
            CommandMessage.Text = ex.Message;
        }
    }

    private void PowerSwitch_Click(object sender, RoutedEventArgs e)
    {
        // The switch always flips the device's real state, so it can never get out of step with the simulation.
        if (sender is Button { DataContext: Actuator actuator })
            ExecuteCommand(sender, !actuator.IsOn);
    }
    private void ExecuteCommand(object sender, bool on)
    {
        if (_controlService == null)
            return;

        if (sender is not Button button ||
            button.DataContext is not Actuator actuator)
            return;

        try
        {
            if (on && actuator is LEDLightController)
            {
                if (!double.TryParse(LedIntensityInput.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double setting)
                    || !double.IsFinite(setting) || setting < 0 || setting > 100)
                {
                    CommandMessage.Text = "Enter an LED intensity from 0 to 100 percent.";
                    LedIntensityInput.Focus();
                    return;
                }
                CommandMessage.Text = _controlService.Set(actuator.DeviceId, true, setting);
            }
            else
            {
                CommandMessage.Text = _controlService.Set(actuator.DeviceId, on);
            }

            ActuatorGrid.Items.Refresh();
            UpdateLedColor();
        }
        catch (ArgumentException ex)
        {
            CommandMessage.Text = ex.Message;
        }
    }
}
