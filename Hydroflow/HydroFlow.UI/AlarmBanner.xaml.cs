using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HydroFlow.Core;

namespace HydroFlow.UI
{
    public record AlarmRow(string DeviceId, string Text, Brush Background, Brush Foreground, string ButtonText);

    public partial class AlarmBanner : UserControl
    {
        private AlarmTracker? _tracker;

        public AlarmBanner()
        {
            InitializeComponent();
        }

        public void Initialize(AlarmTracker tracker)
        {
            _tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
            _tracker.Changed += () => Dispatcher.Invoke(Refresh);
            Refresh();
        }

        private void Refresh()
        {
            if (_tracker == null) return;
            var entries = _tracker.Active;
            AlarmList.ItemsSource = entries.Select(ToRow).ToList();
        }

            
        // Colours come from Theme.xaml, so the banner matches the rest of the dark theme.
        private static Brush Res(string key) => (Brush)Application.Current.FindResource(key);

        private static AlarmRow ToRow(AlarmEntry a)
        {
            string time = a.Timestamp.ToLocalTime().ToString("HH:mm:ss");

            if (a.IsCleared)
                return new AlarmRow(a.DeviceId, $"{time}  {a.Message}  (back to normal)",
                    Res("NormalPanelBrush"), Res("AccentBrush"), "Dismiss");

            return a.Status == DeviceStatus.Alarm
                ? new AlarmRow(a.DeviceId, $"{time}  {a.Message}",
                    Res("AlarmPanelBrush"), Res("AlarmBrush"), "Acknowledge")
                : new AlarmRow(a.DeviceId, $"{time}  {a.Message}",
                    Res("WarningPanelBrush"), Res("WarningBrush"), "Acknowledge");
        }

        private void Acknowledge_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: string id })
                _tracker?.Acknowledge(id);
        }

        private void DismissAll_Click(object sender, RoutedEventArgs e)
        {
            if (_tracker == null) return;

            // Active returns a copy, so removing entries while looping is safe.
            foreach (var entry in _tracker.Active.Where(a => a.IsCleared))
                _tracker.Acknowledge(entry.DeviceId);
        }
    }
}