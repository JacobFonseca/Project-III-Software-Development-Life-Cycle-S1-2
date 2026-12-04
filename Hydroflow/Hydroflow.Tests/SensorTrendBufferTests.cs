/*
 * File: SensorTrendBufferTests.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-99
 *
 * Checks bounded real readings, packet filtering and irregular timestamps.
 */
using HydroFlow.Controller.Dashboard;
using HydroFlow.Core;

namespace HydroFlow.Tests;

[TestClass]
public class SensorTrendBufferTests
{
    private static TelemetryPacket Packet(string type, double value, DateTime time) =>
        new("PH-01", type, value, "pH", time, DeviceStatus.Normal);

    [TestMethod]
    public void Add_MoreThanCapacity_KeepsNewestRealReadingsAndTimestamps()
    {
        var buffer = new SensorTrendBuffer("PH-01", 3);
        var time = DateTime.UtcNow;
        foreach (int second in new[] { 0, 2, 9, 20 })
            buffer.Add(Packet("Sensor", second, time.AddSeconds(second)));
        Assert.AreEqual(3, buffer.Points.Count);
        CollectionAssert.AreEqual(new[] { 2.0, 9.0, 20.0 }, buffer.Points.Select(p => p.Value).ToArray());
        Assert.AreEqual(time.AddSeconds(9), buffer.Points[1].Timestamp);
    }

    [TestMethod]
    public void Add_AlarmCommandActuatorOrInvalidValue_DoesNotInventTrendPoints()
    {
        var buffer = new SensorTrendBuffer("PH-01");
        foreach (var type in new[] { "Alarm", "Command", "Actuator" })
            Assert.IsFalse(buffer.Add(Packet(type, 0, DateTime.UtcNow)));
        Assert.IsFalse(buffer.Add(Packet("Sensor", double.NaN, DateTime.UtcNow)));
        Assert.IsFalse(buffer.Add(Packet("Sensor", double.PositiveInfinity, DateTime.UtcNow)));
        Assert.AreEqual(0, buffer.Points.Count);
    }

    [TestMethod]
    public void Add_DuplicateEarlierOrOtherSensor_LeavesCurrentHistoryUnchanged()
    {
        var buffer = new SensorTrendBuffer("PH-01");
        var time = DateTime.UtcNow;
        Assert.IsTrue(buffer.Add(Packet("Sensor", 6, time)));
        Assert.IsFalse(buffer.Add(Packet("Sensor", 7, time)));
        Assert.IsFalse(buffer.Add(Packet("Sensor", 8, time.AddSeconds(-1))));
        Assert.IsFalse(buffer.Add(new TelemetryPacket("EC-01", "Sensor", 2, "mS/cm", time.AddSeconds(1), DeviceStatus.Normal)));
        Assert.AreEqual(6.0, buffer.Points.Single().Value);
    }

    [TestMethod]
    public void Dashboard_AlarmChangesStatusWithoutChangingTrend()
    {
        var dashboard = new DashboardReadings();
        var time = DateTime.UtcNow;
        dashboard.ApplyReading(Packet("Sensor", 6, time));
        dashboard.ApplyReading(Packet("Sensor", 6.2, time.AddSeconds(3)));
        dashboard.ApplyAlarm(Packet("Alarm", 0, time.AddSeconds(4)));
        Assert.AreEqual(2, dashboard.Find("PH-01")!.TrendPoints.Count);
        Assert.AreEqual(6.2, dashboard.Find("PH-01")!.Value);
    }
}
