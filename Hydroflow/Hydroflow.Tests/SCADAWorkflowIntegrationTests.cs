/*
 * File: SCADAWorkflowIntegrationTests.cs
 * Project: HydroFlow SCADA
 *
 * Tests automatic actuator commands, sensor thresholds,
 * alarm transitions and manual overrides.
 */

using System;
using System.Collections.Generic;
using System.Linq;
using HydroFlow.Core;
using HydroFlow.Controller;
using HydroFlow.Devices;

namespace Hydroflow.Tests
{
    [TestClass]
    public class SCADAWorkflowIntegrationTests
    {
        private class FakeDataSource : IDataSource
        {
            public double ReadNext()
            {
                return 0;
            }
        }

        private Simulation _simulation = null!;
        private IMessageBus _bus = null!;
        private SCADAController _controller = null!;
        private CommandInvoker _invoker = null!;

        private Actuator _phPump = null!;
        private Actuator _nutrientPump = null!;
        private Actuator _valve = null!;
        private Actuator _fan = null!;

        private List<TelemetryPacket> _packets = null!;

        [TestInitialize]
        public void Setup()
        {
            _simulation = new Simulation(
                file => new FakeDataSource());

            _bus = _simulation.Bus;

            _packets = new List<TelemetryPacket>();

            _bus.Subscribe(packet => _packets.Add(packet));

            _controller = new SCADAController(_bus);
            _invoker = new CommandInvoker(_bus);

            _phPump = _simulation.Actuators.First(
                a => a.DeviceId == "PHP-01");

            _nutrientPump = _simulation.Actuators.First(
                a => a.DeviceId == "NUT-01");

            _valve = _simulation.Actuators.First(
                a => a.DeviceId == "VLV-01");

            _fan = _simulation.Actuators.First(
                a => a.DeviceId == "FAN-01");

            new PhAutomation(_bus, _invoker, _phPump);

            new NutrientAutomation(
                _bus, _invoker, _nutrientPump);

            new RefillAutomation(_bus, _invoker, _valve);

            new ClimateAutomation(_bus, _invoker, _fan);
        }

        // Helper method to publish a simulated sensor reading.
        private void PublishReading(
            string deviceId, double value, string unit)
        {
            _bus.Publish(new TelemetryPacket(
                deviceId,
                "Sensor",
                value,
                unit,
                DateTime.UtcNow,
                DeviceStatus.Normal));
        }

        // Helper method to count commands for a device.
        private int CountCommands(string deviceId)
        {
            return _packets.Count(p =>
                p.Type == "Command" &&
                p.DeviceId == deviceId);
        }

        // WF-01: Low pH starts base dosing.
        [TestMethod]
        public void WF01_LowPh_StartsBaseDosing()
        {
            // Act
            PublishReading("PH-01", 5.2, "pH");

            // Assert
            Assert.IsTrue(_phPump.IsOn);
            Assert.AreEqual(50.0, _phPump.Setting);
            Assert.AreEqual(1, CountCommands("PHP-01"));
        }

        // WF-02: High pH starts acid dosing.
        [TestMethod]
        public void WF02_HighPh_StartsAcidDosing()
        {
            // Act
            PublishReading("PH-01", 7.5, "pH");

            // Assert
            Assert.IsTrue(_phPump.IsOn);
            Assert.AreEqual(-50.0, _phPump.Setting);
            Assert.AreEqual(1, CountCommands("PHP-01"));
        }

        // WF-03: Normal pH stops automatic dosing.
        [TestMethod]
        public void WF03_NormalPh_StopsDosing()
        {
            // Arrange
            PublishReading("PH-01", 5.2, "pH");

            // Act
            PublishReading("PH-01", 6.0, "pH");

            // Assert
            Assert.IsFalse(_phPump.IsOn);
            Assert.AreEqual(0.0, _phPump.Setting);
            Assert.AreEqual(2, CountCommands("PHP-01"));
        }

        // WF-04: Repeated low pH does not duplicate commands.
        [TestMethod]
        public void WF04_RepeatedPh_NoDuplicateCommands()
        {
            // Act
            PublishReading("PH-01", 5.2, "pH");
            PublishReading("PH-01", 5.1, "pH");
            PublishReading("PH-01", 5.0, "pH");

            // Assert
            Assert.IsTrue(_phPump.IsOn);
            Assert.AreEqual(1, CountCommands("PHP-01"));
        }

        // WF-05: Changes from base dosing to acid dosing.
        [TestMethod]
        public void WF05_PhDirectionChanges_SwitchesDosing()
        {
            // Arrange
            PublishReading("PH-01", 5.2, "pH");

            Assert.AreEqual(50.0, _phPump.Setting);

            // Act
            PublishReading("PH-01", 7.5, "pH");

            // Assert
            Assert.IsTrue(_phPump.IsOn);
            Assert.AreEqual(-50.0, _phPump.Setting);
            Assert.AreEqual(2, CountCommands("PHP-01"));
        }

        // WF-06: Manual OFF command is respected.
        [TestMethod]
        public void WF06_PhManualOverride_PumpRemainsOff()
        {
            // Arrange
            PublishReading("PH-01", 5.2, "pH");

            var manualInvoker = new CommandInvoker(_bus);

            manualInvoker.Run(new ActuatorCommand(
                _phPump, false, 0));

            // Act
            PublishReading("PH-01", 5.1, "pH");

            // Assert
            Assert.IsFalse(_phPump.IsOn);
            Assert.AreEqual(2, CountCommands("PHP-01"));
        }

        // WF-07: Low EC starts nutrient dosing.
        [TestMethod]
        public void WF07_LowEC_StartsNutrientPump()
        {
            // Act
            PublishReading("EC-01", 1.2, "mS/cm");

            // Assert
            Assert.IsTrue(_nutrientPump.IsOn);
            Assert.AreEqual(50.0, _nutrientPump.Setting);
            Assert.AreEqual(1, CountCommands("NUT-01"));
        }

        // WF-08: Normal EC stops nutrient dosing.
        [TestMethod]
        public void WF08_NormalEC_StopsNutrientPump()
        {
            // Arrange
            PublishReading("EC-01", 1.2, "mS/cm");

            // Act
            PublishReading("EC-01", 1.8, "mS/cm");

            // Assert
            Assert.IsFalse(_nutrientPump.IsOn);
            Assert.AreEqual(0.0, _nutrientPump.Setting);
            Assert.AreEqual(2, CountCommands("NUT-01"));
        }

        // WF-09: High EC stops automatic nutrient dosing.
        [TestMethod]
        public void WF09_HighEC_StopsNutrientPump()
        {
            // Arrange
            PublishReading("EC-01", 1.2, "mS/cm");

            // Act
            PublishReading("EC-01", 2.8, "mS/cm");

            // Assert
            Assert.IsFalse(_nutrientPump.IsOn);
            Assert.AreEqual(2, CountCommands("NUT-01"));
        }

        // WF-10: Repeated low EC does not duplicate commands.
        [TestMethod]
        public void WF10_RepeatedLowEC_NoDuplicateCommands()
        {
            // Act
            PublishReading("EC-01", 1.2, "mS/cm");
            PublishReading("EC-01", 1.1, "mS/cm");
            PublishReading("EC-01", 0.9, "mS/cm");

            // Assert
            Assert.IsTrue(_nutrientPump.IsOn);
            Assert.AreEqual(1, CountCommands("NUT-01"));
        }

        // WF-11: Dosing duration test will be added separately.

        // WF-12: Manual nutrient pump OFF is respected.
        [TestMethod]
        public void WF12_NutrientManualOverride_PumpRemainsOff()
        {
            // Arrange
            PublishReading("EC-01", 1.2, "mS/cm");

            var manualInvoker = new CommandInvoker(_bus);

            manualInvoker.Run(new ActuatorCommand(
                _nutrientPump, false, 0));

            // Act
            PublishReading("EC-01", 1.1, "mS/cm");

            // Assert
            Assert.IsFalse(_nutrientPump.IsOn);
            Assert.AreEqual(2, CountCommands("NUT-01"));
        }

        // WF-13: Low water level opens the valve.
        [TestMethod]
        public void WF13_LowWaterLevel_ValveOpens()
        {
            // Act
            PublishReading("WL-01", 25, "%");

            // Assert
            Assert.IsTrue(_valve.IsOn);
            Assert.AreEqual(1.0, _valve.Setting);
            Assert.AreEqual(1, CountCommands("VLV-01"));
        }

        // WF-14: Warning during refill keeps the valve open.
        [TestMethod]
        public void WF14_WaterLevelWarning_ValveRemainsOpen()
        {
            // Arrange
            PublishReading("WL-01", 25, "%");

            // Act
            PublishReading("WL-01", 35, "%");

            // Assert
            Assert.IsTrue(_valve.IsOn);
            Assert.AreEqual(1, CountCommands("VLV-01"));
        }

        // WF-15: Normal water level closes the valve.
        [TestMethod]
        public void WF15_NormalWaterLevel_ValveCloses()
        {
            // Arrange
            PublishReading("WL-01", 25, "%");

            // Act
            PublishReading("WL-01", 82, "%");

            // Assert
            Assert.IsFalse(_valve.IsOn);
            Assert.AreEqual(2, CountCommands("VLV-01"));
        }

        // WF-16: High humidity starts the exhaust fan.
        [TestMethod]
        public void WF16_HighHumidity_FanTurnsOn()
        {
            // Act
            PublishReading("HUM-01", 80, "%");

            // Assert
            Assert.IsTrue(_fan.IsOn);
            Assert.AreEqual(1, CountCommands("FAN-01"));
        }

        // WF-17: Normal humidity stops the exhaust fan.
        [TestMethod]
        public void WF17_NormalHumidity_FanTurnsOff()
        {
            // Arrange
            PublishReading("HUM-01", 80, "%");

            // Act
            PublishReading("HUM-01", 60, "%");

            // Assert
            Assert.IsFalse(_fan.IsOn);
            Assert.AreEqual(2, CountCommands("FAN-01"));
        }

        // WF-18: A LOW alarm followed by a HIGH alarm
        // publishes a second Alarm packet.
        [TestMethod]
        public void WF18_AlarmDirectionChanges_NewAlarmPublished()
        {
            // Arrange: Publish a LOW pH alarm.
            PublishReading("PH-01", 5.2, "pH");

            var firstAlarms = _packets.Where(p =>
                p.Type == "Alarm" &&
                p.DeviceId == "PH-01").ToList();

            Assert.AreEqual(1, firstAlarms.Count);
            Assert.AreEqual(DeviceStatus.Alarm, firstAlarms[0].Status);
            Assert.AreEqual("ALARM: pH LOW", firstAlarms[0].Message);

            // Act: Change directly from LOW to HIGH.
            PublishReading("PH-01", 7.5, "pH");

            // Assert: A second Alarm packet must be published.
            var alarms = _packets.Where(p =>
                p.Type == "Alarm" &&
                p.DeviceId == "PH-01").ToList();

            Assert.AreEqual(2, alarms.Count);
            Assert.AreEqual(DeviceStatus.Alarm, alarms[1].Status);
            Assert.AreEqual("ALARM: pH HIGH", alarms[1].Message);
        }

        // WF-19: Multiple devices respond independently.
        [TestMethod]
        public void WF19_MultipleSensors_ActuatorsRespondIndependently()
        {
            // Act
            PublishReading("PH-01", 5.2, "pH");
            PublishReading("EC-01", 1.2, "mS/cm");
            PublishReading("WL-01", 25, "%");
            PublishReading("HUM-01", 80, "%");

            // Assert
            Assert.IsTrue(_phPump.IsOn);
            Assert.IsTrue(_nutrientPump.IsOn);
            Assert.IsTrue(_valve.IsOn);
            Assert.IsTrue(_fan.IsOn);

            Assert.AreEqual(4, _invoker.History.Count);

            Assert.AreEqual(
                DeviceStatus.Alarm,
                _controller.GetLatest("PH-01")!.Status);

            Assert.AreEqual(
                DeviceStatus.Warning,
                _controller.GetLatest("EC-01")!.Status);

            Assert.AreEqual(
                DeviceStatus.Alarm,
                _controller.GetLatest("WL-01")!.Status);

            Assert.AreEqual(
                DeviceStatus.Alarm,
                _controller.GetLatest("HUM-01")!.Status);
        }
    }
}