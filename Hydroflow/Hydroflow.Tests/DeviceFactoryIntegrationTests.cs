/*
 * File: DeviceFactoryIntegrationTests.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-81
 *
 * Runs real devices created by the factory through the controller, dashboard and logger.
 */

using HydroFlow.Controller;
using HydroFlow.Controller.Dashboard;
using HydroFlow.Core;
using HydroFlow.Devices;
using HydroFlow.Devices.Water;
using HydroFlow.Devices.Nutrients;
using HydroFlow.Logging;

namespace HydroFlow.Tests;

[TestClass]
public class DeviceFactoryIntegrationTests
{
    private sealed class FixedSource(double value) : IDataSource
    {
        public double ReadNext() => value;
    }

    [TestMethod]
    public void Create_AllDeviceTypes_ReachDashboardAndLoggerOnOneBus()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            var bus = new MessageBus();
            using var logger = new SqliteTelemetryLogger(path);
            logger.Attach(bus);
            _ = new SCADAController(bus);
            var factory = new DeviceFactory();
            factory.Register("air", (id, name) => new AirTempSensor(id, name, new FixedSource(23), bus));
            factory.Register("humidity", (id, name) => new HumiditySensor(id, name, new FixedSource(65), bus));
            factory.Register("water", (id, name) => new WaterLevelSensor(id, name, new FixedSource(60), bus));
            factory.Register("temperature", (id, name) => new WaterTempSensor(id, name, new FixedSource(22), bus));
            factory.Register("ph", (id, name) => new pHSensor(id, name, new FixedSource(6.2), bus));
            factory.Register("ec", (id, name) => new NutrientECSensor(id, name, new FixedSource(1.8), bus));
            factory.Register("par", (id, name) => new PARLightSensor(id, name, new FixedSource(515), bus));
            factory.Register("fan", (id, name) => new ExhaustFanController(id, name, new FixedSource(1000), bus));
            factory.Register("valve", (id, name) => new WaterSolenoidValve(id, name, new FixedSource(1), bus));
            factory.Register("phPump", (id, name) => new pHDosingPump(id, name, new FixedSource(50), bus));
            factory.Register("ecPump", (id, name) => new NutrientDosingPump(id, name, new FixedSource(50), bus));
            factory.Register("led", (id, name) => new LEDLightController(id, name, new FixedSource(75), bus));
            string[] types = { "air", "humidity", "water", "temperature", "ph", "ec", "par", "fan", "valve", "phPump", "ecPump", "led" };
            string[] ids = { "AIR-01", "HUM-01", "WL-01", "WT-01", "PH-01", "EC-01", "PAR-01", "FAN-01", "VLV-01", "PHP-01", "NUT-01", "LED-01" };
            var devices = types.Select((type, i) => factory.Create(type, ids[i], type)).ToArray();
            var dashboard = new DashboardReadings();
            dashboard.AddDevices(devices);
            bus.Subscribe(p => { dashboard.ApplyReading(p); dashboard.ApplyAlarm(p); });

            foreach (var sensor in devices.OfType<Sensor>()) sensor.Tick();
            foreach (var actuator in devices.OfType<Actuator>()) actuator.Tick();

            Assert.AreEqual(7, devices.OfType<Sensor>().Count());
            Assert.AreEqual(5, devices.OfType<Actuator>().Count());
            Assert.AreEqual(12, dashboard.Rows.Count);
            Assert.IsTrue(dashboard.Rows.All(r => r.Value.HasValue && r.LastUpdated.HasValue));
            var readings = logger.ReadAll().Where(p => p.Type is "Sensor" or "Actuator").ToArray();
            Assert.AreEqual(12, readings.Length);
            CollectionAssert.AreEquivalent(ids, readings.Select(p => p.DeviceId).ToArray());
            Assert.AreEqual("lux", dashboard.Find("PAR-01")!.Unit);
            Assert.AreEqual("%", dashboard.Find("LED-01")!.Unit);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [TestMethod]
    public void Create_RealLight_CommandPublishesOnRegisteredBus()
    {
        var bus = new MessageBus();
        var packets = new List<TelemetryPacket>();
        bus.Subscribe(packets.Add);
        var factory = new DeviceFactory();
        factory.Register("led", (id, name) => new LEDLightController(id, name, new FixedSource(75), bus));
        var light = (LEDLightController)factory.Create("LED", "LED-01", "Grow light");
        var invoker = new CommandInvoker(bus);

        invoker.Run(new ActuatorCommand(light, true, 60));

        Assert.AreEqual("Grow light", light.Name);
        Assert.IsTrue(light.IsOn);
        Assert.AreEqual(60.0, packets.Single(p => p.Type == "Actuator").Value);
        Assert.AreEqual(1, packets.Count(p => p.Type == "Command"));
    }
}
