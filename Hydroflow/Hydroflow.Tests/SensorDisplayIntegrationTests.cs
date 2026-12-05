using HydroFlow.Controller.Dashboard;
using HydroFlow.Core;
using HydroFlow.Devices;
using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Hydroflow.Tests
{
    [TestClass]
    public class SensorDisplayIntegrationTests
    {
        // Fake data source that provides changing sensor readings.
        private class FakeDataSource : IDataSource
        {
            private readonly double[] _values;
            private int _index = 0;

            public FakeDataSource(params double[] values)
            {
                _values = values;
            }

            public double ReadNext()
            {
                double value = _values[_index];
                _index = (_index + 1) % _values.Length;
                return value;
            }
        }

        // Creates a simulation without using actual data files.
        private Simulation CreateSimulation()
        {
            return new Simulation(file => file switch
            {
                "water_level.txt" => new FakeDataSource(75, 50, 15, 12),
                "water_temp.txt" => new FakeDataSource(22, 24, 28),
                "air_temp.txt" => new FakeDataSource(24, 25),
                "humidity.txt" => new FakeDataSource(65, 71),
                "ph.txt" => new FakeDataSource(6, 6.5),
                "ec.txt" => new FakeDataSource(1.8, 2.0),
                "par_light.txt" => new FakeDataSource(450, 500),
                _ => new FakeDataSource(0)
            });
        }

        // Connects the simulation to the dashboard.
        private DashboardReadings CreateDashboard(Simulation simulation)
        {
            DashboardReadings dashboard = new DashboardReadings();

            dashboard.AddDevices(
                simulation.Sensors.Cast<Device>()
                    .Concat(simulation.Actuators));

            simulation.Bus.Subscribe(packet =>
            {
                if (packet.Type == "Sensor" || packet.Type == "Actuator")
                    dashboard.ApplyReading(packet);
                else if (packet.Type == "Alarm")
                    dashboard.ApplyAlarm(packet);
            });


            return dashboard;
        }

        [TestMethod]
        public void AllSensors_AppearOnDashboard()
        {
            // Arrange
            Simulation simulation = CreateSimulation();
            DashboardReadings dashboard = CreateDashboard(simulation);

            string[] sensorIds =
            {
            "AIR-01",
            "HUM-01",
            "WL-01",
            "WT-01",
            "PH-01",
            "EC-01",
            "PAR-01"
        };

            // Act
            simulation.Tick();

            // Assert
            Assert.AreEqual(7, simulation.Sensors.Count);

            foreach (string id in sensorIds)
            {
                var row = dashboard.Find(id);

                Assert.IsNotNull(row);
                Assert.IsNotNull(row.Value);
            }
        }

        [TestMethod]
        public void WaterLevel_UpdatesDashboard()
        {
            // Arrange
            Simulation simulation = CreateSimulation();
            DashboardReadings dashboard = CreateDashboard(simulation);

            // Act
            simulation.Tick();

            var row = dashboard.Find("WL-01");

            // Assert
            Assert.IsNotNull(row);
            Assert.AreEqual("Water Level", row.Name);
            Assert.AreEqual(75.0, row.Value);
            Assert.AreEqual("%", row.Unit);
        }

        [TestMethod]
        public void WaterTemperature_UpdatesDashboard()
        {
            // Arrange
            Simulation simulation = CreateSimulation();
            DashboardReadings dashboard = CreateDashboard(simulation);

            // Act
            simulation.Tick();

            var row = dashboard.Find("WT-01");

            // Assert
            Assert.IsNotNull(row);
            Assert.AreEqual("Water Temperature", row.Name);
            Assert.AreEqual(22.0, row.Value);
            Assert.AreEqual("°C", row.Unit);
        }

        [TestMethod]
        public void Sensors_DisplayCorrectUnits()
        {
            // Arrange
            Simulation simulation = CreateSimulation();
            DashboardReadings dashboard = CreateDashboard(simulation);

            // Act
            simulation.Tick();

            // Assert
            Assert.AreEqual("°C", dashboard.Find("AIR-01")!.Unit);
            Assert.AreEqual("%", dashboard.Find("HUM-01")!.Unit);
            Assert.AreEqual("%", dashboard.Find("WL-01")!.Unit);
            Assert.AreEqual("°C", dashboard.Find("WT-01")!.Unit);
            Assert.AreEqual("pH", dashboard.Find("PH-01")!.Unit);
            Assert.AreEqual("mS/cm", dashboard.Find("EC-01")!.Unit);
            Assert.AreEqual("lux", dashboard.Find("PAR-01")!.Unit);
        }

        [TestMethod]
        public void MultipleTicks_UpdateExistingRow()
        {
            // Arrange
            Simulation simulation = CreateSimulation();
            DashboardReadings dashboard = CreateDashboard(simulation);

            // Act
            simulation.Tick();

            var firstRow = dashboard.Find("WL-01");

            Assert.IsNotNull(firstRow);
            Assert.AreEqual(75.0, firstRow.Value);

            simulation.Tick();

            var updatedRow = dashboard.Find("WL-01");

            // Assert
            Assert.IsNotNull(updatedRow);
            Assert.AreEqual(50.0, updatedRow.Value);
            Assert.AreSame(firstRow, updatedRow);
            Assert.AreEqual(12, dashboard.Rows.Count);
        }

        [TestMethod]
        public void LowWaterLevel_DisplaysCorrectValue()
        {
            // Arrange
            Simulation simulation = CreateSimulation();
            DashboardReadings dashboard = CreateDashboard(simulation);

            // Act
            simulation.Tick(); // 75%
            simulation.Tick(); // 50%
            simulation.Tick(); // 15%

            // Assert
            Assert.AreEqual(15.0, dashboard.Find("WL-01")!.Value);

            simulation.Tick(); // 12%

            Assert.AreEqual(12.0, dashboard.Find("WL-01")!.Value);
            Assert.AreEqual("%", dashboard.Find("WL-01")!.Unit);
        }

        [TestMethod]
        public void SensorAlarm_UpdatesDashboardStatus()
        {
            // Arrange
            Simulation simulation = CreateSimulation();
            DashboardReadings dashboard = CreateDashboard(simulation);

            simulation.Tick();

            TelemetryPacket alarm = new TelemetryPacket(
                "WL-01",
                "Alarm",
                15,
                "%",
                DateTime.UtcNow,
                DeviceStatus.Alarm);

            // Act
            simulation.Bus.Publish(alarm);

            // Assert
            var row = dashboard.Find("WL-01");

            Assert.IsNotNull(row);
            Assert.AreEqual(DeviceStatus.Alarm, row.AlertStatus);
            Assert.AreEqual(1, dashboard.ActiveAlertCount);
            Assert.IsTrue(dashboard.HasActiveAlerts);
        }

        [TestMethod]
        public void AlarmPacket_DoesNotOverwriteSensorReading()
        {
            // Arrange
            Simulation simulation = CreateSimulation();
            DashboardReadings dashboard = CreateDashboard(simulation);

            simulation.Tick();

            TelemetryPacket alarm = new TelemetryPacket(
                "WL-01",
                "Alarm",
                15,
                "%",
                DateTime.UtcNow,
                DeviceStatus.Alarm);

            // Act
            simulation.Bus.Publish(alarm);

            var row = dashboard.Find("WL-01");

            // Assert
            Assert.IsNotNull(row);
            Assert.AreEqual(75.0, row.Value);
            Assert.AreEqual("%", row.Unit);
            Assert.AreEqual(DeviceStatus.Alarm, row.AlertStatus);
        }
    }
}
