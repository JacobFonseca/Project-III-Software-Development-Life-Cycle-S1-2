/*
 * File: PARLightSensorIntegrationTests.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-53
 *
 * Integration test for the real path from par_light.txt through LoopingFileReader and PARLightSensor to the MessageBus.
 */

using HydroFlow.Core;
using HydroFlow.Devices;
using System.Globalization; 

namespace HydroFlow.Tests;

[TestClass]
public class PARLightSensorIntegrationTests
{
    /*
     * Purpose: Confirm Tick calls publish readings that follow the sample file in order,
     * wrap back to the first value, and carry the expected packet details.
     */
    [TestMethod]
    public void Tick_SampleFile_DeliversValuesInLoopingOrder()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "data", "par_light.txt");
        Assert.IsTrue(File.Exists(path), $"Sample data file was not copied to the test output: {path}");

        var reader = new LoopingFileReader(path);
        var bus = new MessageBus();
        var received = new List<TelemetryPacket>();
        bus.Subscribe(p => received.Add(p));
        var sensor = new PARLightSensor("PAR-01", "PAR Light Sensor", reader, bus);

        // Read the sample file so the test follows whatever values it holds.
        var values = File.ReadAllLines(path)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => double.Parse(line.Trim(), CultureInfo.InvariantCulture))
            .ToArray();

        // Two extra ticks prove the reader wraps back to the first value.
        int ticks = values.Length + 2;
        for (int i = 0; i < ticks; i++)
            sensor.Tick();

        var expectedValues = Enumerable.Range(0, ticks).Select(i => values[i % values.Length]).ToArray();
        CollectionAssert.AreEqual(expectedValues, received.Select(p => p.Value).ToArray());

        foreach (var packet in received)
        {
            Assert.AreEqual("PAR-01", packet.DeviceId);
            Assert.AreEqual("Sensor", packet.Type);
            Assert.AreEqual("lux", packet.Unit);
            Assert.AreEqual(DeviceStatus.Normal, packet.Status);
            Assert.AreEqual(DateTimeKind.Utc, packet.Timestamp.Kind);
        }
    }
}
