using System;
using System.IO;
using System.Linq;
using HydroFlow.Core;
using HydroFlow.Devices;
using HydroFlow.Controller;

namespace Hydroflow.Tests;

[TestClass]
public class ClimateAutomationOverrideTests
{
    private string _path = null!;
    private MessageBus _bus = null!;
    private Actuator _fan = null!;
    private CommandInvoker _operator = null!;

    [TestInitialize]
    public void Setup()
    {
        _path = Path.GetTempFileName();
        File.WriteAllText(_path, "0\n");

        var simulation = new Simulation(file => new LoopingFileReader(_path));
        _bus = (MessageBus)simulation.Bus;
        _fan = simulation.Actuators.First(a => a.DeviceId == "FAN-01");

        _ = new ClimateAutomation(_bus, new CommandInvoker(_bus), _fan);

        // A second invoker stands in for the operator clicking the control panel.
        _operator = new CommandInvoker(_bus);
    }

    [TestCleanup]
    public void Cleanup()
    {
        File.Delete(_path);
    }

    private void PublishHumidity(DeviceStatus status)
    {
        _bus.Publish(new TelemetryPacket(
            "HUM-01", "Alarm", 72.0, "%",
            DateTime.UtcNow, status, "Humidity"));
    }

    private void OperatorSetsFan(bool on)
    {
        _operator.Run(new ActuatorCommand(_fan, on, on ? 1000 : 0));
    }

    // US-3: the operator turns the fan off during a humidity alert and it stays off.
    [TestMethod]
    public void ManualOff_DuringAlert_FanStaysOff()
    {
        PublishHumidity(DeviceStatus.Warning);
        Assert.IsTrue(_fan.IsOn);

        OperatorSetsFan(false);
        PublishHumidity(DeviceStatus.Alarm);

        Assert.IsFalse(_fan.IsOn);
    }

    // Once humidity is normal, automatic control comes back for the next alert.
    [TestMethod]
    public void ManualOff_ThenHumidityNormal_NextAlertTurnsFanOn()
    {
        PublishHumidity(DeviceStatus.Warning);
        OperatorSetsFan(false);

        PublishHumidity(DeviceStatus.Normal);
        PublishHumidity(DeviceStatus.Warning);

        Assert.IsTrue(_fan.IsOn);
    }

    // The automation's own OFF must not count as the operator.
    [TestMethod]
    public void AutomaticOff_IsNotTreatedAsManual()
    {
        PublishHumidity(DeviceStatus.Warning);
        PublishHumidity(DeviceStatus.Normal);
        Assert.IsFalse(_fan.IsOn);

        PublishHumidity(DeviceStatus.Warning);

        Assert.IsTrue(_fan.IsOn);
    }

    // Switching off while humidity is normal does not block the next alert.
    [TestMethod]
    public void ManualOff_WhileHumidityNormal_DoesNotBlockNextAlert()
    {
        OperatorSetsFan(true);
        OperatorSetsFan(false);

        PublishHumidity(DeviceStatus.Warning);

        Assert.IsTrue(_fan.IsOn);
    }

    // Switching the fan back on during an alert clears the pause.
    [TestMethod]
    public void ManualOn_DuringAlert_ClearsOverride()
    {
        PublishHumidity(DeviceStatus.Warning);
        OperatorSetsFan(false);
        OperatorSetsFan(true);

        PublishHumidity(DeviceStatus.Normal);
        Assert.IsFalse(_fan.IsOn);

        PublishHumidity(DeviceStatus.Warning);
        Assert.IsTrue(_fan.IsOn);
    }
}