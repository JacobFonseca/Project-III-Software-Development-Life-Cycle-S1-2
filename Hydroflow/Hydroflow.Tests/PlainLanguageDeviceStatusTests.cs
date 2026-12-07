using System;
using System.Linq;
using System.Collections.Generic;
using HydroFlow.Core;
using HydroFlow.Devices;
using HydroFlow.Controller;
using HydroFlow.Controller.Dashboard;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HydroFlow.Tests;

[TestClass]
public class PlainLanguageDeviceStatusTests
{
    private Simulation _simulation = null!;
    private DashboardReadings _dashboard = null!;
    private ActuatorControlService _service = null!;

    private class FakeSource : IDataSource
    {
        public double ReadNext() => 0;
    }

    [TestInitialize]
    public void Setup()
    {
        _simulation = new Simulation(
            _ => new FakeSource());

        _dashboard = new DashboardReadings();

        _dashboard.AddDevices(
            _simulation.Sensors
                .Cast<Device>()
                .Concat(_simulation.Actuators));

        _service = new ActuatorControlService(
            _simulation.Actuators,
            _simulation.Bus);

        _simulation.Bus.Subscribe(packet =>
        {
            _dashboard.ApplyReading(packet);
            _dashboard.ApplyAlarm(packet);
        });
    }

    private DashboardRow GetRow(string deviceId)
    {
        return _dashboard.Find(deviceId)
            ?? throw new InvalidOperationException(
                $"Missing device: {deviceId}");
    }

    private void PublishReading(
        string deviceId,
        double value,
        string unit,
        string type = "Actuator")
    {
        _simulation.Bus.Publish(
            new TelemetryPacket(
                deviceId,
                type,
                value,
                unit,
                DateTime.UtcNow,
                DeviceStatus.Normal));
    }

    // Valve should display Open when powered on.
    [TestMethod]
    public void WaterValve_On_DisplaysOpen()
    {
        _service.Set("VLV-01", true);

        PublishReading("VLV-01", 1, "");

        Assert.AreEqual(
            "Open",
            GetRow("VLV-01").DisplayValue);
    }

    // Valve should display Closed when powered off.
    [TestMethod]
    public void WaterValve_Off_DisplaysClosed()
    {
        _service.Set("VLV-01", false);

        PublishReading("VLV-01", 0, "");

        Assert.AreEqual(
            "Closed",
            GetRow("VLV-01").DisplayValue);
    }

    // Fan displays ON together with its feedback speed.
    [TestMethod]
    public void ExhaustFan_On_DisplaysSpeed()
    {
        _service.Set("FAN-01", true);

        PublishReading("FAN-01", 1200, "rpm");

        Assert.AreEqual(
            "ON - 1200 rpm",
            GetRow("FAN-01").DisplayValue);
    }

    // Fan displays OFF when powered off.
    [TestMethod]
    public void ExhaustFan_Off_DisplaysZeroSpeed()
    {
        _service.Set("FAN-01", false);

        PublishReading("FAN-01", 0, "rpm");

        Assert.AreEqual(
            "OFF - 0 rpm",
            GetRow("FAN-01").DisplayValue);
    }

    // Both dosing pumps display ON with their flow rate.
    [TestMethod]
    [DataRow("PHP-01")]
    [DataRow("NUT-01")]
    public void DosingPump_On_DisplaysRate(
        string deviceId)
    {
        _service.Set(deviceId, true);

        PublishReading(deviceId, 10, "mL/min");

        Assert.AreEqual(
            "ON - 10 mL/min",
            GetRow(deviceId).DisplayValue);
    }

    // Both dosing pumps display OFF correctly.
    [TestMethod]
    [DataRow("PHP-01")]
    [DataRow("NUT-01")]
    public void DosingPump_Off_DisplaysZeroRate(
        string deviceId)
    {
        _service.Set(deviceId, false);

        PublishReading(deviceId, 0, "mL/min");

        Assert.AreEqual(
            "OFF - 0 mL/min",
            GetRow(deviceId).DisplayValue);
    }

    // Zero feedback does not mean the pump is OFF.
    [TestMethod]
    [DataRow("PHP-01")]
    [DataRow("NUT-01")]
    public void Pump_OnWithZeroFeedback_RemainsOn(
        string deviceId)
    {
        _service.Set(deviceId, true);

        PublishReading(deviceId, 0, "mL/min");

        Assert.AreEqual(
            "ON - 0 mL/min",
            GetRow(deviceId).DisplayValue);
    }

    // Valve state must not depend on feedback alone.
    [TestMethod]
    public void Valve_OnWithZeroFeedback_DisplaysOpen()
    {
        _service.Set("VLV-01", true);

        PublishReading("VLV-01", 0, "");

        Assert.AreEqual(
            "Open",
            GetRow("VLV-01").DisplayValue);
    }

    // Negative pH dosing feedback is preserved.
    [TestMethod]
    public void PhPump_NegativeRate_IsPreserved()
    {
        _service.Set("PHP-01", true);

        PublishReading("PHP-01", -25, "mL/min");

        Assert.AreEqual(
            "ON - -25 mL/min",
            GetRow("PHP-01").DisplayValue);
    }

    // Sensor formatting remains unchanged.
    [TestMethod]
    [DataRow("AIR-01", 24.5, "°C", "24.5 °C")]
    [DataRow("HUM-01", 65.0, "%", "65 %")]
    [DataRow("PH-01", 6.2, "pH", "6.2 pH")]
    [DataRow("EC-01", 1.8, "mS/cm", "1.8 mS/cm")]
    [DataRow("WL-01", 80.0, "%", "80 %")]
    [DataRow("WT-01", 20.5, "°C", "20.5 °C")]
    [DataRow("PAR-01", 450.0, "lux", "450 lux")]
    public void SensorReading_PreservesFormatting(
        string deviceId,
        double value,
        string unit,
        string expected)
    {
        PublishReading(
            deviceId, value, unit, "Sensor");

        Assert.AreEqual(
            expected,
            GetRow(deviceId).DisplayValue);
    }

    // LED intensity keeps its percentage format.
    [TestMethod]
    public void LedLight_PreservesPercentage()
    {
        _service.Set("LED-01", true);

        PublishReading("LED-01", 80, "%");

        Assert.AreEqual(
            "80 %",
            GetRow("LED-01").DisplayValue);
    }

    // Devices without readings display Waiting.
    [TestMethod]
    public void DeviceWithoutReading_DisplaysWaiting()
    {
        Assert.AreEqual(
            "Waiting",
            GetRow("PH-01").DisplayValue);
    }

    // Dashboard updates when a device changes state.
    [TestMethod]
    public void Valve_StateChange_UpdatesDisplay()
    {
        _service.Set("VLV-01", false);
        PublishReading("VLV-01", 0, "");

        Assert.AreEqual(
            "Closed",
            GetRow("VLV-01").DisplayValue);

        _service.Set("VLV-01", true);
        PublishReading("VLV-01", 1, "");

        Assert.AreEqual(
            "Open",
            GetRow("VLV-01").DisplayValue);
    }

    // WPF receives notification when display text changes.
    [TestMethod]
    public void StateChange_NotifiesDisplayValue()
    {
        _service.Set("FAN-01", false);
        PublishReading("FAN-01", 0, "rpm");

        var row = GetRow("FAN-01");

        var changes = new List<string?>();

        row.PropertyChanged += (_, args) =>
            changes.Add(args.PropertyName);

        _service.Set("FAN-01", true);

        // Keep feedback unchanged to isolate power state.
        PublishReading("FAN-01", 0, "rpm");

        CollectionAssert.Contains(
            changes,
            nameof(DashboardRow.DisplayValue));

        Assert.AreEqual(
            "ON - 0 rpm",
            row.DisplayValue);
    }

    // Alarm packets must not overwrite device readings.
    [TestMethod]
    public void AlarmPacket_PreservesDisplayValue()
    {
        PublishReading(
            "PH-01", 7.1, "pH", "Sensor");

        _simulation.Bus.Publish(
            new TelemetryPacket(
                "PH-01",
                "Alarm",
                0,
                "pH",
                DateTime.UtcNow,
                DeviceStatus.Alarm));

        var row = GetRow("PH-01");

        Assert.AreEqual(
            "7.1 pH",
            row.DisplayValue);

        Assert.AreEqual(
            DeviceStatus.Alarm,
            row.AlertStatus);
    }

    // All registered devices remain available.
    [TestMethod]
    public void Dashboard_ContainsAllTwelveDevices()
    {
        Assert.AreEqual(
            12,
            _dashboard.Rows.Count);
    }
}