
using System;
using System.Collections.Generic;
using System.Linq;
using HydroFlow.Core;
using HydroFlow.Controller;
using HydroFlow.Devices.Nutrients;

namespace HydroFlow.Tests;

[TestClass]
public class NutrientAutomationTests
{
    private IMessageBus _bus = null!;
    private Actuator _pump = null!;
    private CommandInvoker _invoker = null!;
    private List<TelemetryPacket> _packets = null!;
    private DateTime _now;

    private class FakeSource : IDataSource
    {
        public double ReadNext() => 0;
    }

    [TestInitialize]
    public void Setup()
    {
        _now = DateTime.UtcNow;
        _bus = new MessageBus();

        _pump = new NutrientDosingPump(
            "NUT-01",
            "Nutrient Pump",
            new FakeSource(),
            _bus);

        _invoker = new CommandInvoker(_bus);
        _packets = new List<TelemetryPacket>();

        _bus.Subscribe(p => _packets.Add(p));
    }

    private void StartAutomation(double cooldown = 30)
    {
        _ = new NutrientAutomation(
            _bus,
            _invoker,
            _pump,
            clock: () => _now,
            cooldownSeconds: cooldown);
    }

    private void PublishEC(double value)
    {
        _bus.Publish(new TelemetryPacket(
            "EC-01",
            "Sensor",
            value,
            "mS/cm",
            _now,
            DeviceStatus.Normal));
    }

    private void AdvanceTime(double seconds)
    {
        _now = _now.AddSeconds(seconds);
    }

    [TestMethod]
    public void LowEC_StartsPump()
    {
        StartAutomation();

        PublishEC(1.0);

        Assert.IsTrue(_pump.IsOn);
        Assert.AreEqual(50.0, _pump.Setting);
    }

    [TestMethod]
    public void NormalEC_DoesNotStartPump()
    {
        StartAutomation();

        PublishEC(1.8);

        Assert.IsFalse(_pump.IsOn);
    }

    [TestMethod]
    public void RecoveredEC_StopsPump()
    {
        StartAutomation();

        PublishEC(1.0);
        PublishEC(1.8);

        Assert.IsFalse(_pump.IsOn);
    }

    [TestMethod]
    public void MaximumDuration_StopsPump()
    {
        StartAutomation();

        PublishEC(1.0);
        AdvanceTime(10);
        PublishEC(1.0);

        Assert.IsFalse(_pump.IsOn);
    }

    [TestMethod]
    public void BeforeMaximumDuration_PumpRemainsOn()
    {
        StartAutomation();

        PublishEC(1.0);
        AdvanceTime(9);
        PublishEC(1.0);

        Assert.IsTrue(_pump.IsOn);
    }

    [TestMethod]
    public void Cooldown_PreventsImmediateRedosing()
    {
        StartAutomation();

        PublishEC(1.0);
        PublishEC(1.8);
        PublishEC(1.0);

        Assert.IsFalse(_pump.IsOn);
    }

    [TestMethod]
    public void Cooldown_PreventsEarlyRedosing()
    {
        StartAutomation();

        PublishEC(1.0);
        PublishEC(1.8);

        AdvanceTime(29);
        PublishEC(1.0);

        Assert.IsFalse(_pump.IsOn);
    }

    [TestMethod]
    public void Cooldown_AllowsDosingAfterExpiry()
    {
        StartAutomation();

        PublishEC(1.0);
        PublishEC(1.8);

        AdvanceTime(30);
        PublishEC(1.0);

        Assert.IsTrue(_pump.IsOn);
    }

    [TestMethod]
    [DataRow(5.0)]
    [DataRow(15.0)]
    [DataRow(60.0)]
    public void CustomCooldown_IsRespected(double cooldown)
    {
        StartAutomation(cooldown);

        PublishEC(1.0);
        PublishEC(1.8);

        AdvanceTime(cooldown - 1);
        PublishEC(1.0);

        Assert.IsFalse(_pump.IsOn);

        AdvanceTime(1);
        PublishEC(1.0);

        Assert.IsTrue(_pump.IsOn);
    }

    [TestMethod]
    public void RepeatedLowEC_DoesNotDuplicateCommands()
    {
        StartAutomation();

        PublishEC(1.0);
        PublishEC(1.1);
        PublishEC(1.2);

        int commands = _packets.Count(p =>
            p.Type == "Command" &&
            p.DeviceId == "NUT-01");

        Assert.AreEqual(1, commands);
    }

    [TestMethod]
    public void ManualOff_IsRespected()
    {
        StartAutomation();

        PublishEC(1.0);

        _invoker.Run(new ActuatorCommand(
            _pump, false, 0));

        PublishEC(1.0);

        Assert.IsFalse(_pump.IsOn);
    }

    [TestMethod]
    public void PersistentLowEC_DoesNotRepeatCompletedDose()
    {
        StartAutomation();

        PublishEC(1.0);

        AdvanceTime(10);
        PublishEC(1.0);

        AdvanceTime(60);
        PublishEC(1.0);

        Assert.IsFalse(_pump.IsOn);
    }

    [TestMethod]
    public void Recovery_DoesNotBypassCooldown()
    {
        StartAutomation();

        PublishEC(1.0);

        AdvanceTime(10);
        PublishEC(1.0);

        PublishEC(1.8);
        AdvanceTime(5);
        PublishEC(1.0);

        Assert.IsFalse(_pump.IsOn);
    }

    [TestMethod]
    [DataRow(0.0)]
    [DataRow(-10.0)]
    [DataRow(double.NaN)]
    [DataRow(double.PositiveInfinity)]
    public void InvalidCooldown_IsRejected(double cooldown)
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(
            () => StartAutomation(cooldown));
    }

    [TestMethod]
    public void OtherSensors_DoNotActivateNutrientPump()
    {
        StartAutomation();

        _bus.Publish(new TelemetryPacket(
            "PH-01",
            "Sensor",
            1.0,
            "pH",
            _now,
            DeviceStatus.Normal));

        Assert.IsFalse(_pump.IsOn);
    }
}
