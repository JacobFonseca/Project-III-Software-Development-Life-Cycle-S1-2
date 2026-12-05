/*
 * File: DashboardAlarmSummaryTests.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-107
 *
 * Checks that current device alerts and pending acknowledgements are distinct.
 */
using HydroFlow.Controller.Dashboard;
using HydroFlow.Core;

namespace HydroFlow.Tests;

[TestClass]
public class DashboardAlarmSummaryTests
{
    [TestMethod]
    public void Alarm_ReturnsToNormal_StillNeedsAcknowledgement()
    {
        var bus = new MessageBus();
        var tracker = new AlarmTracker(bus);
        var dashboard = new DashboardReadings();
        bus.Subscribe(p => dashboard.ApplyAlarm(p));
        bus.Publish(new TelemetryPacket("WT-01", "Alarm", 28, "°C", DateTime.UtcNow, DeviceStatus.Alarm, "High water temperature"));
        Assert.AreEqual(1, dashboard.ActiveAlertCount);
        Assert.AreEqual(1, tracker.Active.Count);

        bus.Publish(new TelemetryPacket("WT-01", "Alarm", 20, "°C", DateTime.UtcNow, DeviceStatus.Normal));
        Assert.AreEqual("All normal", dashboard.HealthText);
        Assert.AreEqual(1, tracker.Active.Count);
        Assert.IsTrue(tracker.Active[0].IsCleared);

        tracker.Acknowledge("WT-01");
        Assert.AreEqual(0, tracker.Active.Count);
        Assert.AreEqual(0, dashboard.ActiveAlertCount);
    }
}
