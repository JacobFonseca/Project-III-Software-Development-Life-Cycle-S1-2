/*
 * File: LoggerDiagnosticsView.xaml.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-63
 *
 * Reads a small, bounded set of saved rows from the logger and shows them.
 * It refreshes every few seconds instead of on every telemetry tick.
 */

using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using HydroFlow.Logging;

namespace HydroFlow.UI
{
    public partial class LoggerDiagnosticsView : UserControl
    {
        // Newest rows shown. Kept small so each refresh is one short query.
        public const int RecentLimit = 50;

        private readonly DispatcherTimer _refreshTimer = new() { Interval = TimeSpan.FromSeconds(5) };
        private SqliteTelemetryLogger? _logger;
        private bool _isCompact;

        // Presentation only. The filter and the logger are retained when this view moves.
        public bool IsCompact
        {
            get => _isCompact;
            set
            {
                _isCompact = value;
                HistoryTitle.Text = value ? "Event history (preview)" : "Event history";
                HistoryTitle.FontSize = value ? 15 : 18;
                SummaryText.FontSize = value ? 11 : 13;
                DateColumn.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
                StatusColumn.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
                TimeColumn.Header = value ? "Date & time" : "Time";
                TimeColumn.Binding = new Binding("Time")
                {
                    StringFormat = value ? "{0:yyyy-MM-dd h:mm:ss tt}" : "{0:h:mm:ss tt}"
                };
                EntriesGrid.RowHeight = value ? 30 : 42;
                EntriesGrid.ColumnHeaderHeight = value ? 30 : 38;
            }
        }

        /*
         * Purpose: Build the view. The timer only runs while the view is on screen.
         */
        public LoggerDiagnosticsView()
        {
            InitializeComponent();
            _refreshTimer.Tick += (_, _) => Refresh();
            Loaded += (_, _) => { Refresh(); _refreshTimer.Start(); };
            Unloaded += (_, _) => _refreshTimer.Stop();
        }

        /*
         * Purpose: Give the view the app's logger. Null means logging is off.
         */
        public void ShowLogger(SqliteTelemetryLogger? logger)
        {
            _logger = logger;
            Refresh();
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e) => Refresh();

        private void FilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // The initial selection is set before the rest of the view is built.
            if (IsLoaded)
                Refresh();
        }

        /*
         * Purpose: Read the row count, failed saves and the newest alarms and commands.
         */
        private void Refresh()
        {
            if (_logger is null)
            {
                SummaryText.Text = "Logging is off. hydroflow.db could not be opened when the app started.";
                EntriesGrid.ItemsSource = null;
                NoEventsText.Visibility = Visibility.Collapsed;
                return;
            }

            try
            {
                string[] types = FilterComboBox.SelectedIndex switch
                {
                    1 => new[] { "Alarm" },
                    2 => new[] { "Command" },
                    _ => new[] { "Alarm", "Command" }
                };
                string description = FilterComboBox.SelectedIndex switch
                {
                    1 => "alarms",
                    2 => "commands",
                    _ => "alarms and commands"
                };

                long rows = _logger.CountRows();

                // Filter in the query before taking 50 rows. Refresh keeps the current selection.
                var entries = _logger.ReadRecent(RecentLimit, types)
                    .Select(p => new
                    {
                        Time = p.Timestamp.ToLocalTime(),
                        p.DeviceId,
                        p.Type,
                        p.Status,
                        p.Message
                    })
                    .ToList();
                EntriesGrid.ItemsSource = entries;
                SummaryText.Text = $"{rows} packets saved. Showing {entries.Count} {description} (newest {RecentLimit} matching events).";
                SummaryText.ToolTip = _logger.DatabasePath;
                NoEventsText.Visibility = entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex) when (ex is Microsoft.Data.Sqlite.SqliteException or ObjectDisposedException)
            {
                SummaryText.Text = "Could not read event history: " + ex.Message;
                EntriesGrid.ItemsSource = null;
                NoEventsText.Visibility = Visibility.Collapsed;
            }

            int failed = _logger.FailedCount;
            ErrorText.Visibility = failed > 0 ? Visibility.Visible : Visibility.Collapsed;
            ErrorText.Text = failed > 0
                ? $"{failed} packets could not be saved. Last error: {_logger.LastError?.Message}"
                : "";
        }
    }
}

