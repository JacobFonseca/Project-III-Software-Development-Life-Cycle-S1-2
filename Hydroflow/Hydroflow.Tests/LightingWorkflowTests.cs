/*
 * File: LightingWorkflowTests.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-7
 *
 * Checks real lighting controls, feedback and the separate PAR reading.
 */

using HydroFlow.Controller;
using HydroFlow.Controller.Dashboard;
using HydroFlow.Core;
using HydroFlow.Devices;

namespace HydroFlow.Tests;

[TestClass]
public class LightingWorkflowTests
{
    private sealed class FixedSource(double value) : IDataSource
    {
        public double ReadNext() => value;
    }

    [TestMethod]
    public void Lighting_CommandAndTick_KeepUnitsColorAndSeparateParReading()
    {
        var simulation = new Simulation(file => new FixedSource(file == "par_light.txt" ? 515 : 75));
        var dashboard = new DashboardReadings();
        dashboard.AddDevices(simulation.Sensors.Cast<Device>().Concat(simulation.Actuators));
        simulation.Bus.Subscribe(p => dashboard.ApplyReading(p));
        var packets = new List<TelemetryPacket>();
        simulation.Bus.Subscribe(packets.Add);
        var service = new ActuatorControlService(simulation.Actuators, simulation.Bus);

        service.SetLedColor("LED-01", LedColor.White);
        service.Set("LED-01", true, 60);
        Assert.AreEqual(60.0, dashboard.Find("LED-01")!.Value);
        simulation.Tick();

        var light = simulation.Actuators.OfType<LEDLightController>().Single();
        Assert.AreEqual(60.0, light.Setting);
        Assert.AreEqual(LedColor.White, light.Color);
        Assert.AreEqual(75.0, dashboard.Find("LED-01")!.Value);
        Assert.AreEqual("%", dashboard.Find("LED-01")!.Unit);
        Assert.AreEqual(515.0, dashboard.Find("PAR-01")!.Value);
        Assert.AreEqual("lux", dashboard.Find("PAR-01")!.Unit);
        Assert.AreEqual(2, packets.Count(p => p.Type == "Command"));
    }

    [TestMethod]
    [DataRow(-1.0)]
    [DataRow(101.0)]
    [DataRow(double.NaN)]
    [DataRow(double.PositiveInfinity)]
    public void Lighting_InvalidSetting_KeepsPreviousSettingAndPublishesNothing(double setting)
    {
        var simulation = new Simulation(_ => new FixedSource(75));
        var service = new ActuatorControlService(simulation.Actuators, simulation.Bus);
        service.Set("LED-01", true, 60);
        var packets = new List<TelemetryPacket>();
        simulation.Bus.Subscribe(packets.Add);

        Assert.ThrowsException<ArgumentOutOfRangeException>(() => service.Set("LED-01", true, setting));
        Assert.AreEqual(60.0, simulation.Actuators.Single(a => a.DeviceId == "LED-01").Setting);
        Assert.AreEqual(0, packets.Count);
    }

    [TestMethod]
    public void Lighting_SettingWhileOff_DoesNotTurnOnLight()
    {
        var simulation = new Simulation(_ => new FixedSource(75));
        var service = new ActuatorControlService(simulation.Actuators, simulation.Bus);
        service.Set("LED-01", false, 50);
        var light = simulation.Actuators.Single(a => a.DeviceId == "LED-01");
        Assert.IsFalse(light.IsOn);
        Assert.AreEqual(50.0, light.Setting);
        Assert.AreEqual(0.0, light.GetPacket().Value);
    }
}
