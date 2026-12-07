/*
 * File: MainWindow.xaml.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-38
 *
 * Displays the latest reading from each HydroFlow device, grouped by module.
 */

using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using System.Windows.Input;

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
        private ControlPanel? _controlPanel;
        private LoggerDiagnosticsView? _historyView;

        // IMessageBus has no Unsubscribe, so packets that arrive after the window closes are ignored.
        private bool _isClosed;
        private AlarmTracker? _alarmTracker;

        // The window owns the only tick loop, because Simulation has no timer of its own.
        private DispatcherTimer? _timer;

        // HF-98: used by the host-only demo controls window.
        private Simulation? _simulation;
        private Window? _hostWindow;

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

            _controlPanel = new ControlPanel();
            _controlPanel.AdvancedControlsRequested += () => MainTabs.SelectedIndex = 1;
            _historyView = new LoggerDiagnosticsView();
            AttachViews();
            AlertBadge.DataContext = _dashboard;
            HealthText.DataContext = _dashboard;
            Closed += OnWindowClosed;

            // HF-98: Ctrl+Shift+H opens the host controls. Testers are not told about it.
            PreviewKeyDown += (_, e) =>
            {
                if (e.Key == Key.H && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
                    OpenHostControls();
            };
        }

        /*
         * Purpose: Show the simulation's packets and tick every device once per second.
         * The window subscribes before the first tick so no reading is missed.
         */
        public void Start(Simulation simulation, double pollingSeconds = AppSettings.DefaultPollingSeconds)
        {
            ArgumentNullException.ThrowIfNull(simulation);
            _simulation = simulation;
            if (!double.IsFinite(pollingSeconds) || pollingSeconds < AppSettings.MinPollingSeconds
                || pollingSeconds > AppSettings.MaxPollingSeconds)
                throw new ArgumentOutOfRangeException(nameof(pollingSeconds), "Polling must be from 0.2 to 2 seconds.");

            // Only one tick loop may run.
            if (_timer is not null)
                throw new InvalidOperationException("The simulation is already running.");

            // All registered devices are listed right away, then fill in as readings arrive.
            _dashboard.AddDevices(simulation.Sensors.Cast<Device>().Concat(simulation.Actuators));
            _sensorIds.UnionWith(simulation.Sensors.Select(sensor => sensor.DeviceId));
            ClimatePanel.Rows = ModuleRows(DeviceModules.Climate);
            WaterPanel.Rows = ModuleRows(DeviceModules.Water);
            NutrientsPanel.Rows = ModuleRows(DeviceModules.Nutrients);
            LightingPanel.Rows = ModuleRows(DeviceModules.Lighting);
            DeviceCountText.Text = $"{_dashboard.Rows.Count} devices";

            ShowReadingsFrom(simulation.Bus);

            // HF-67: show active alarms from the Alarm packets on the same bus.
            _alarmTracker = new AlarmTracker(simulation.Bus);
            _alarmTracker.Changed += UpdateAcknowledgementCount;
            var banner = new AlarmBanner();
            banner.Initialize(_alarmTracker);
            UpdateAcknowledgementCount();
            AlarmBannerSlot.Content = banner;

            // HF-64: actuator control panel (Kadeema) in its slot, so the operator can switch devices ON and OFF.
            _controlPanel!.Initialize(simulation);
            _historyView!.ShowLogger(Logger);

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
                var latest = _dashboard.Rows.Max(r => r.LastUpdatedLocal);
                ReadingsSummaryText.Text = $"Updated {latest:h:mm:ss tt}";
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
         * Purpose: Keep pending acknowledgements separate from current device alerts.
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

        // HF-106: Display both sensors and actuators in each module.
        private IEnumerable<DashboardRow> ModuleRows(string module) =>
            _dashboard.Rows.Where(row => row.Module == module).ToArray();
        private void MainTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // ComboBox selection events also bubble through the tab control.
            if (ReferenceEquals(e.Source, MainTabs))
                AttachViews();
        }

        /*
         * Purpose: Move the same controls and history between the overview and full tabs.
         * State, filter selection and subscriptions are kept when the host changes.
         */
        private void AttachViews()
        {
            if (_controlPanel is null || _historyView is null)
                return;

            OverviewControlsSlot.Content = null;
            ControlPanelSlot.Content = null;
            OverviewHistorySlot.Content = null;
            HistoryTabSlot.Content = null;
            bool overview = MainTabs.SelectedIndex == 0;
            _controlPanel.IsCompact = overview;
            _historyView.IsCompact = overview;
            if (overview)
            {
                OverviewControlsSlot.Content = _controlPanel;
                OverviewHistorySlot.Content = _historyView;
            }
            else
            {
                ControlPanelSlot.Content = _controlPanel;
                HistoryTabSlot.Content = _historyView;
            }
        }

        private void OverviewBody_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (OverviewControlsCard is null)
                return;
            bool narrow = e.NewSize.Width < 820;
            OverviewBody.ColumnDefinitions[1].Width = narrow ? new GridLength(0) : new GridLength(320);
            Grid.SetColumn(OverviewControlsCard, narrow ? 0 : 1);
            Grid.SetRow(OverviewControlsCard, narrow ? 1 : 0);
            SensorPanels.Margin = narrow ? new Thickness(0) : new Thickness(0, 0, 12, 0);
        }

        private void DiagnosticsButton_Click(object sender, RoutedEventArgs e)
        {
            MainTabs.SelectedIndex = 2;
        }

        /*
        * Purpose: Open the host-only window that forces sensor readings for a UX test or demo.
        */
        private void OpenHostControls()
        {
            if (_simulation is null) return;
            if (_hostWindow is not null) { _hostWindow.Activate(); return; }

            _hostWindow = new HostControlsWindow(_simulation) { Owner = this };
            _hostWindow.Closed += (_, _) => _hostWindow = null;
            _hostWindow.Show();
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

