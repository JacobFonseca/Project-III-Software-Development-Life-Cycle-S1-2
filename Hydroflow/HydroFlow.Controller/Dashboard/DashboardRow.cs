/*
 * File: DashboardRow.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-59
 *
 * One device on the dashboard: its module, latest reading, when that reading arrived,
 * and its alert status from the controller (HF-97).
 */

using System.ComponentModel;
using HydroFlow.Core;

namespace HydroFlow.Controller.Dashboard;

public class DashboardRow : INotifyPropertyChanged
{
    private readonly SensorTrendBuffer _trend;
    private double? _value;
    private string _unit;
    private DeviceStatus _status = DeviceStatus.Normal;
    private DateTime? _lastUpdated;
    private DeviceStatus _alertStatus = DeviceStatus.Normal;

    // HF-106: actual actuator operating state.
    private bool? _isOn;

    /*
     * Purpose: Create a row for a device that has not reported yet.
     */
    public DashboardRow(string deviceId, string name, string module, string unit)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            throw new ArgumentException("Device id is required.", nameof(deviceId));

        DeviceId = deviceId;
        _trend = new SensorTrendBuffer(deviceId);
        Name = name ?? "";
        Module = module ?? DeviceModules.Other;
        _unit = unit ?? "";
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string DeviceId { get; }
    public IReadOnlyList<SensorTrendPoint> TrendPoints => _trend.Points;
    public string TrendSummary => _trend.Points.Count < 2 ? "Waiting for trend readings" :
        $"Last {_trend.Points.Count} readings | {_trend.Points[0].Timestamp.ToLocalTime():h:mm:ss tt} to {_trend.Points[^1].Timestamp.ToLocalTime():h:mm:ss tt} | min {_trend.Points.Min(p => p.Value):0.##}, max {_trend.Points.Max(p => p.Value):0.##} {Unit}";
    public string Name { get; }
    public string Module { get; }

    // HF-106: plain-language actuator status.
    public bool? IsOn
    {
        get => _isOn;
        private set
        {
            if (Set(ref _isOn, value, nameof(IsOn)))
                OnPropertyChanged(nameof(DisplayValue));
        }
    }

    public string DisplayValue
    {
        get
        {
            if (DeviceId == "VLV-01" && IsOn.HasValue)
                return IsOn.Value ? "Open" : "Closed";

            if (!Value.HasValue)
                return "Waiting";

            string reading = $"{Value.Value:0.##} {Unit}".Trim();

            if (IsOn.HasValue &&
                (DeviceId == "FAN-01" ||
                 DeviceId == "PHP-01" ||
                 DeviceId == "NUT-01"))
            {
                return $"{(IsOn.Value ? "ON" : "OFF")} - {reading}";
            }

            return reading;
        }
    }

    internal void UpdateActuatorState(bool isOn)
    {
        IsOn = isOn;
    }

    // Null until the first reading arrives.
    public double? Value
    {
        get => _value;
        private set
        {
            if (Set(ref _value, value, nameof(Value)))
                OnPropertyChanged(nameof(DisplayValue));
        }
    }

    public string Unit
    {
        get => _unit;
        private set
        {
            if (Set(ref _unit, value, nameof(Unit)))
                OnPropertyChanged(nameof(DisplayValue));
        }
    }

    // Status carried by the latest reading packet.
    public DeviceStatus Status
    {
        get => _status;
        private set => Set(ref _status, value, nameof(Status));
    }

    // Packet time of the latest reading, in UTC. Null until the first reading.
    public DateTime? LastUpdated
    {
        get => _lastUpdated;
        private set
        {
            if (Set(ref _lastUpdated, value, nameof(LastUpdated)))
                OnPropertyChanged(nameof(LastUpdatedLocal));
        }
    }

    // LastUpdated in the computer's local time, for display.
    public DateTime? LastUpdatedLocal => _lastUpdated?.ToLocalTime();

    // HF-97: status from the latest Alarm packet for this device. Readings never change it.
    public DeviceStatus AlertStatus
    {
        get => _alertStatus;
        private set => Set(ref _alertStatus, value, nameof(AlertStatus));
    }

    /*
     * Purpose: Copy a reading packet into the row. Only DashboardReadings calls this.
     */
    internal void ApplyReading(TelemetryPacket packet)
    {
        if (_trend.Add(packet))
        {
            OnPropertyChanged(nameof(TrendPoints));
            OnPropertyChanged(nameof(TrendSummary));
        }
        Value = packet.Value;
        Unit = packet.Unit;
        Status = packet.Status;
        LastUpdated = packet.Timestamp.Kind == DateTimeKind.Local
            ? packet.Timestamp.ToUniversalTime()
            : DateTime.SpecifyKind(packet.Timestamp, DateTimeKind.Utc);
    }

    /*
     * Purpose: Take the status from an Alarm packet. The reading values are left as they are.
     */
    internal void ApplyAlarm(TelemetryPacket packet)
    {
        AlertStatus = packet.Status;
    }

    // Returns true when the value changed, so callers only raise events for real changes.
    private bool Set<T>(ref T field, T value, string propertyName)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

