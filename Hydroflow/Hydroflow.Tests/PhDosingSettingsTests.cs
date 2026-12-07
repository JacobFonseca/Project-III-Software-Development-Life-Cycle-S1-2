
using System;
using System.Collections.Generic;
using System.Linq;
using HydroFlow.Core;
using HydroFlow.Controller;
using HydroFlow.Devices;

namespace HydroFlow.Tests;

[TestClass]
public class PhDosingSettingsTests
{
    private Simulation _simulation = null!;
    private ActuatorControlService _service = null!;
    private Actuator _pump = null!;
    private List<TelemetryPacket> _packets = null!;

    private class FakeSource : IDataSource
    {
        public double ReadNext() => 0;
    }

    [TestInitialize]
    public void Setup()
    {
        _simulation = new Simulation(
            _ => new FakeSource());

        _packets = new List<TelemetryPacket>();

        _simulation.Bus.Subscribe(
            packet => _packets.Add(packet));

        _service = new ActuatorControlService(
            _simulation.Actuators,
            _simulation.Bus);

        _pump = _simulation.Actuators.Single(
            a => a.DeviceId == "PHP-01");
    }

    // HF-10: Manual base dosing.
    [TestMethod]
    [DataRow(35.0)]
    [DataRow(45.0)]
    [DataRow(50.0)]
    public void BaseDosing_UsesPositiveSetting(double rate)
    {
        _service.Set("PHP-01", true, rate);

        Assert.IsTrue(_pump.IsOn);
        Assert.AreEqual(rate, _pump.Setting);
    }

    // HF-10: Manual acid dosing.
    [TestMethod]
    [DataRow(-30.0)]
    [DataRow(-45.0)]
    [DataRow(-50.0)]
    public void AcidDosing_UsesNegativeSetting(double rate)
    {
        _service.Set("PHP-01", true, rate);

        Assert.IsTrue(_pump.IsOn);
        Assert.AreEqual(rate, _pump.Setting);
    }

    // HF-10: Settings can change while the pump is OFF.
    [TestMethod]
    [DataRow(35.0)]
    [DataRow(-45.0)]
    public void ApplySetting_WhileOff_RemainsOff(double rate)
    {
        _service.Set("PHP-01", false, rate);

        Assert.IsFalse(_pump.IsOn);
        Assert.AreEqual(rate, _pump.Setting);
        Assert.AreEqual(0.0, _pump.GetPacket().Value);
    }

    // HF-10: Settings can change while the pump is ON.
    [TestMethod]
    public void ApplySetting_WhileOn_RemainsOn()
    {
        _service.Set("PHP-01", true, 35);

        _service.Set("PHP-01", _pump.IsOn, 45);

        Assert.IsTrue(_pump.IsOn);
        Assert.AreEqual(45.0, _pump.Setting);
    }

    // HF-10: Change from base dosing to acid dosing.
    [TestMethod]
    public void ChangeDirection_BaseToAcid()
    {
        _service.Set("PHP-01", true, 35);

        _service.Set("PHP-01", true, -45);

        Assert.IsTrue(_pump.IsOn);
        Assert.AreEqual(-45.0, _pump.Setting);
    }

    // HF-10: Change from acid dosing to base dosing.
    [TestMethod]
    public void ChangeDirection_AcidToBase()
    {
        _service.Set("PHP-01", true, -45);

        _service.Set("PHP-01", true, 35);

        Assert.IsTrue(_pump.IsOn);
        Assert.AreEqual(35.0, _pump.Setting);
    }

    // HF-10: Turning the pump OFF stops dosing.
    [TestMethod]
    public void TurnPumpOff_StopsDosing()
    {
        _service.Set("PHP-01", true, 45);

        _service.Set("PHP-01", false);

        Assert.IsFalse(_pump.IsOn);
        Assert.AreEqual(0.0, _pump.Setting);
        Assert.AreEqual(0.0, _pump.GetPacket().Value);
    }

    // HF-10: Manual dosing publishes a command.
    [TestMethod]
    [DataRow(35.0)]
    [DataRow(-45.0)]
    public void ManualDosing_PublishesCommand(double rate)
    {
        _packets.Clear();

        _service.Set("PHP-01", true, rate);

        var commands = _packets
            .Where(p => p.Type == "Command"
                     && p.DeviceId == "PHP-01")
            .ToList();

        Assert.AreEqual(1, commands.Count);
    }

    // HF-10: Applying a setting while OFF is logged to the bus.
    [TestMethod]
    public void ApplySettingWhileOff_PublishesCommand()
    {
        _packets.Clear();

        _service.Set("PHP-01", false, 45);

        Assert.AreEqual(1, _packets.Count(
            p => p.Type == "Command"
              && p.DeviceId == "PHP-01"));

        Assert.IsFalse(_pump.IsOn);
    }

    // HF-10: Manual dosing publishes actuator telemetry.
    [TestMethod]
    public void ManualDosing_PublishesActuatorTelemetry()
    {
        _packets.Clear();

        _service.Set("PHP-01", true, 35);

        Assert.IsTrue(_packets.Any(
            p => p.Type == "Actuator"
              && p.DeviceId == "PHP-01"
              && p.Value == 35));
    }

    // HF-10: Manual pH dosing must not change other devices.
    [TestMethod]
    public void ManualDosing_DoesNotAffectOtherActuators()
    {
        var others = _simulation.Actuators
            .Where(a => a.DeviceId != "PHP-01")
            .Select(a => new
            {
                Device = a,
                WasOn = a.IsOn,
                PreviousSetting = a.Setting
            })
            .ToList();

        _service.Set("PHP-01", true, 35);

        foreach (var other in others)
        {
            Assert.AreEqual(
                other.WasOn,
                other.Device.IsOn);

            Assert.AreEqual(
                other.PreviousSetting,
                other.Device.Setting);
        }
    }
}
