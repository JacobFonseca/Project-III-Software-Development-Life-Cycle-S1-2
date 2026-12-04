/*
 * File: SensorTrendBuffer.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-99
 *
 * Keeps a small live history for one sensor. Can also be used by HF-114.
 */
using HydroFlow.Core;

namespace HydroFlow.Controller.Dashboard;

public sealed class SensorTrendBuffer
{
    public const int DefaultCapacity = 60;
    private readonly string _deviceId;
    private readonly int _capacity;
    private readonly Queue<SensorTrendPoint> _points = new();

    public SensorTrendBuffer(string deviceId, int capacity = DefaultCapacity)
    {
        if (string.IsNullOrWhiteSpace(deviceId)) throw new ArgumentException("Device id is required.", nameof(deviceId));
        if (capacity < 2) throw new ArgumentOutOfRangeException(nameof(capacity));
        _deviceId = deviceId;
        _capacity = capacity;
    }

    // A snapshot cannot be changed by a chart or another consumer.
    public IReadOnlyList<SensorTrendPoint> Points => _points.ToArray();

    public bool Add(TelemetryPacket packet)
    {
        ArgumentNullException.ThrowIfNull(packet);
        if (packet.DeviceId != _deviceId || packet.Type != "Sensor" || !double.IsFinite(packet.Value))
            return false;

        DateTime time = packet.Timestamp.Kind == DateTimeKind.Local
            ? packet.Timestamp.ToUniversalTime()
            : DateTime.SpecifyKind(packet.Timestamp, DateTimeKind.Utc);
        // Repeated or delayed packets must not draw time backwards.
        if (_points.Count > 0 && time <= _points.Last().Timestamp)
            return false;

        _points.Enqueue(new SensorTrendPoint(time, packet.Value));
        if (_points.Count > _capacity) _points.Dequeue();
        return true;
    }
}
