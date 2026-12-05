using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HydroFlow.Devices;

namespace HydroFlow.UI
{
    /*
     * Task: HF-98
     * Host-only window that forces sensor readings for UX tests and demos.
     */
    public partial class HostControlsWindow : Window
    {
        private readonly Simulation _simulation;

        public HostControlsWindow(Simulation simulation)
        {
            ArgumentNullException.ThrowIfNull(simulation);
            _simulation = simulation;
            InitializeComponent();

            SensorBox.ItemsSource = simulation.Sensors.Select(s => s.DeviceId).ToList();
            SensorBox.SelectedIndex = 0;
            ShowStatus();
        }

        // The scenario buttons store "DEVICE-ID:value" in their Tag.
        private void PresetButton_Click(object sender, RoutedEventArgs e)
        {
            var parts = ((string)((Button)sender).Tag).Split(':');
            _simulation.HoldSensor(parts[0], double.Parse(parts[1], CultureInfo.InvariantCulture));
            ShowStatus();
        }

        private void HoldButton_Click(object sender, RoutedEventArgs e)
        {
            if (SensorBox.SelectedItem is not string id) return;

            if (!double.TryParse(ValueBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                StatusText.Text = "Type a number first.";
                StatusText.Foreground = (Brush)FindResource("AlarmBrush");
                return;
            }

            _simulation.HoldSensor(id, value);
            ShowStatus();
        }

        private void ReleaseButton_Click(object sender, RoutedEventArgs e)
        {
            _simulation.ReleaseAllSensors();
            ShowStatus();
        }

        private void ShowStatus()
        {
            if (_simulation.HeldValues.Count == 0)
            {
                StatusText.Text = "Live data (nothing forced)";
                StatusText.Foreground = (Brush)FindResource("AccentBrush");
            }
            else
            {
                StatusText.Text = "Forcing: " + string.Join(", ",
                    _simulation.HeldValues.Select(kv => $"{kv.Key} = {kv.Value}"));
                StatusText.Foreground = (Brush)FindResource("AlarmBrush");
            }
        }
    }
}