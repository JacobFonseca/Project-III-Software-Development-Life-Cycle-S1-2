using System;
using System.Collections.Generic;
using System.IO;
using HydroFlow.Core;
using HydroFlow.Devices;
using HydroFlow.Controller;

namespace Hydroflow.Tests;

[TestClass]
public class RefillAutomationTests
{
    private string _path = null!;
    private MessageBus _bus = null!;
    private WaterSolenoidValve _valve = null!;
    private RefillAutomation _automation = null!;
    private List<TelemetryPacket> _commands = null!;

    [TestInitialize]
    public void Setup()
    {
        // The valve reads its data from a file, so give it a small temporary one.
        _path = Path.GetTempFileName();
        File.WriteAllText(_path, "0\n");

        _bus = new MessageBus();
        _valve = new WaterSolenoidValve("VLV-01", "Water Valve", new LoopingFileReader(_path), _bus);

        _commands = new List<TelemetryPacket>();
        _bus.Subscribe(p =>
        {
            if (p.Type == "Command")
                _commands.Add(p);
        });

        _automation = new RefillAutomation(_bus, new CommandInvoker(_bus), _valve);
    }

    [TestCleanup]
    public void Cleanup()
    {
        File.Delete(_path);
    }

    private void PublishLevelAlarm(DeviceStatus status, string deviceId = "WL-01", string type = "Alarm")
    {
        _bus.Publish(new TelemetryPacket(
            deviceId, type, 25.0, "%",
            DateTime.UtcNow, status, "Water Level LOW"));
    }

    // US-6: a low water level alarm opens the valve.
    [TestMethod]
    public void LowLevelAlarm_OpensValve()
    {
        PublishLevelAlarm(DeviceStatus.Alarm);

        Assert.IsTrue(_valve.IsOn);
    }

    // A warning is enough to start refilling.
    [TestMethod]
    public void LowLevelWarning_OpensValve()
    {
        PublishLevelAlarm(DeviceStatus.Warning);

        Assert.IsTrue(_valve.IsOn);
    }

    // US-6: when the level is back to normal, the valve closes.
    [TestMethod]
    public void LevelBackToNormal_ClosesValve()
    {
        PublishLevelAlarm(DeviceStatus.Alarm);
        PublishLevelAlarm(DeviceStatus.Normal);

        Assert.IsFalse(_valve.IsOn);
    }

    // Another device's alarm must not open the valve.
    [TestMethod]
    public void OtherDeviceAlarm_IsIgnored()
    {
        PublishLevelAlarm(DeviceStatus.Alarm, deviceId: "HUM-01");

        Assert.IsFalse(_valve.IsOn);
    }

    // Only Alarm packets count, not Sensor packets.
    [TestMethod]
    public void SensorPacket_IsIgnored()
    {
        PublishLevelAlarm(DeviceStatus.Alarm, type: "Sensor");

        Assert.IsFalse(_valve.IsOn);
    }

    // Repeated alarms must not send repeated commands.
    [TestMethod]
    public void ValveAlreadyOn_NoDuplicateCommand()
    {
        PublishLevelAlarm(DeviceStatus.Warning);
        PublishLevelAlarm(DeviceStatus.Alarm);

        Assert.AreEqual(1, _commands.Count);
    }

    // The valve change is published as a Command packet, so the logger saves it.
    [TestMethod]
    public void OpeningTheValve_PublishesCommandPacket()
    {
        PublishLevelAlarm(DeviceStatus.Alarm);

        Assert.AreEqual(1, _commands.Count);
        Assert.AreEqual("VLV-01", _commands[0].DeviceId);
        StringAssert.Contains(_commands[0].Message, "VLV-01");
    }

    // A normal level with the valve already closed does nothing.
    [TestMethod]
    public void NormalLevel_ValveAlreadyOff_NoCommand()
    {
        PublishLevelAlarm(DeviceStatus.Normal);

        Assert.AreEqual(0, _commands.Count);
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        var invoker = new CommandInvoker(_bus);

        Assert.ThrowsException<ArgumentNullException>(() => new RefillAutomation(null!, invoker, _valve));
        Assert.ThrowsException<ArgumentNullException>(() => new RefillAutomation(_bus, null!, _valve));
        Assert.ThrowsException<ArgumentNullException>(() => new RefillAutomation(_bus, invoker, null!));
    }
}