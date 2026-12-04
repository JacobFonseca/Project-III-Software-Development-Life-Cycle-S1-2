/*
 * File: MainWindow.xaml.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-38
 *
 * Displays the latest reading from each HydroFlow device, grouped by module.
 */

using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using HydroFlow.Core;
using HydroFlow.Controller.Dashboard;
using HydroFlow.Devices;
using HydroFlow.Logging;

namespace HydroFlow.UI
{
    public partial class MainWindow : Window
    {
        // One row per device ID, grouped by module. A new reading updates that device's row.
        private readonly DashboardReadings _dashboard = new();
        private readonly HashSet<string> _sensorIds = new();
        private readonly ICollectionView _tileView;

        // IMessageBus has no Unsubscribe, so packets that arrive after the window closes are ignored.
        private bool _isClosed;
        private AlarmTracker? _alarmTracker;

        // The window owns the only tick loop, because Simulation has no timer of its own.
        private DispatcherTimer? _timer;

        // HF-63: set by App. Null when hydroflow.db could not be opened.
        public SqliteTelemetryLogger? Logger { get; set; }

        /*
         * Purpose: Set up the window and connect the readings table to its rows.
         */
        public MainWindow()
        {
            InitializeComponent();

            // HF-59: the grid shows rows under a heading for each module.
            var view = CollectionViewSource.GetDefaultView(_dashboard.Rows);
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(DashboardRow.Module)));
            ReadingsGrid.ItemsSource = view;

            // HF-97: one tile per device in the tiles slot, and the health text in the header.
            var tileSource = new CollectionViewSource { Source = _dashboard.Rows };
            _tileView = tileSource.View;
            _tileView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(DashboardRow.Module)));
            _tileView.Filter = row => row is DashboardRow device && _sensorIds.Contains(device.DeviceId);
            var tiles = new ItemsControl
            {
                ItemsSource = _tileView,
                ItemTemplate = (DataTemplate)FindResource("DeviceTileTemplate")
            };
            tiles.GroupStyle.Add(new GroupStyle
            {
                HeaderTemplate = (DataTemplate)FindResource("ModuleHeaderTemplate"),
                Panel = (ItemsPanelTemplate)FindResource("DeviceTilePanel")
            });
            DeviceTilesSlot.Content = tiles;
            HealthText.DataContext = _dashboard;
            Closed += OnWindowClosed;
        }

        /*
         * Purpose: Show the simulation's packets and tick every device once per second.
         * The window subscribes before the first tick so no reading is missed.
         */
        public void Start(Simulation simulation, double pollingSeconds = AppSettings.DefaultPollingSeconds)
        {
            ArgumentNullException.ThrowIfNull(simulation);
            if (!double.IsFinite(pollingSeconds) || pollingSeconds < AppSettings.MinPollingSeconds
                || pollingSeconds > AppSettings.MaxPollingSeconds)
                throw new ArgumentOutOfRangeException(nameof(pollingSeconds), "Polling must be from 0.2 to 2 seconds.");

            // Only one tick loop may run.
            if (_timer is not null)
                throw new InvalidOperationException("The simulation is already running.");

            // All registered devices are listed right away, then fill in as readings arrive.
            _dashboard.AddDevices(simulation.Sensors.Cast<Device>().Concat(simulation.Actuators));
            _sensorIds.UnionWith(simulation.Sensors.Select(sensor => sensor.DeviceId));
            _tileView.Refresh();

            ShowReadingsFrom(simulation.Bus);

            // HF-67: show active alarms from the Alarm packets on the same bus.
            _alarmTracker = new AlarmTracker(simulation.Bus);
            _alarmTracker.Changed += UpdateAcknowledgementCount;
            var banner = new AlarmBanner();
            banner.Initialize(_alarmTracker);
            UpdateAcknowledgementCount();
            AlarmBannerSlot.Content = banner;

            // HF-64: actuator control panel (Kadeema) in its slot, so the operator can switch devices ON and OFF.
            var controlPanel = new ControlPanel();
            controlPanel.Initialize(simulation);
            ControlPanelSlot.Content = controlPanel;
            EventHistoryView.ShowLogger(Logger);

            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(pollingSeconds) };
            _timer.Tick += (_, _) => simulation.Tick();
            _timer.Start();
        }

        /*
         * Purpose: Start showing packets published on the given message bus.
         * Start calls this before the first tick.
         */
        public void ShowReadingsFrom(IMessageBus bus)
        {
            ArgumentNullException.ThrowIfNull(bus);
            bus.Subscribe(OnPacketReceived);

            // HF-97: alarms have their own handler, because the reading handler skips them.
            bus.Subscribe(OnAlarmReceived);
        }

        /*
         * Purpose: Refresh the displayed reading for the device that sent the packet.
         */
        private void OnPacketReceived(TelemetryPacket packet)
        {
            // Alarm and Command packets reuse the device ID, so only readings may change a row.
            if (packet.Type != "Sensor" && packet.Type != "Actuator") return;

            // MessageBus calls subscribers on the publisher's thread, so move to the UI thread first.
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.InvokeAsync(() => OnPacketReceived(packet));
                return;
            }

            if (_isClosed)
                return;

            if (_dashboard.ApplyReading(packet))
            {
                EmptyMessage.Visibility = Visibility.Collapsed;
                int received = _dashboard.Rows.Count(r => r.Value.HasValue);
                var latest = _dashboard.Rows.Max(r => r.LastUpdatedLocal);
                ReadingsSummaryText.Text = $"{received} of {_dashboard.Rows.Count} devices reporting | Last update {latest:h:mm:ss tt}";
            }
        }

        /*
         * Purpose: Update the device's tile colour and the alert count from an Alarm packet.
         * The device's latest reading is kept.
         */
        private void OnAlarmReceived(TelemetryPacket packet)
        {
            if (packet.Type != "Alarm") return;

            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.InvokeAsync(() => OnAlarmReceived(packet));
                return;
            }

            if (_isClosed)
                return;

            _dashboard.ApplyAlarm(packet);
        }

        /*
         * Purpose: Select the existing event history tab.
         */
        private void UpdateAcknowledgementCount()
        {
            if (_isClosed)
                return;
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.InvokeAsync(UpdateAcknowledgementCount);
                return;
            }
            int count = _alarmTracker?.Active.Count ?? 0;
            AcknowledgementText.Text = count == 0 ? "No events awaiting acknowledgement" :
                $"{count} event{(count == 1 ? "" : "s")} awaiting acknowledgement";
        }

        private void DiagnosticsButton_Click(object sender, RoutedEventArgs e)
        {
            MainTabs.SelectedIndex = 2;
        }

        /*
         * Purpose: Stop the tick loop and ignore any later packets once the window closes.
         */
        private void OnWindowClosed(object? sender, EventArgs e)
        {
            _isClosed = true;
            _timer?.Stop();
            if (_alarmTracker is not null)
                _alarmTracker.Changed -= UpdateAcknowledgementCount;
        }
    }
}

