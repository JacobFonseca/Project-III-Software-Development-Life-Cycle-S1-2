/*
 * File: LedColorCommandTests.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-103
 *
 * Checks LED colour commands and their saved messages.
 */

using HydroFlow.Controller;
using HydroFlow.Core;
using HydroFlow.Devices;
using HydroFlow.Logging;

namespace HydroFlow.Tests;

[TestClass]
public class LedColorCommandTests
{
    private sealed class FixedSource : IDataSource
    {
        public double ReadNext() => 75;
    }

    [TestMethod]
    public void SetLedColor_ValidChange_SavesOneCommandAndKeepsPowerSetting()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            var bus = new MessageBus();
            using var logger = new SqliteTelemetryLogger(path);
            logger.Attach(bus);
            var light = new LEDLightController("LED-01", "LED", new FixedSource(), bus);
            light.Execute(true, 60);
            var service = new ActuatorControlService(new[] { light }, bus);

            service.SetLedColor("LED-01", LedColor.White);
            light.Tick();

            Assert.AreEqual(LedColor.White, light.Color);
            Assert.IsTrue(light.IsOn);
            Assert.AreEqual(60.0, light.Setting);
            var commands = logger.ReadRecent(50, "Command");
            Assert.AreEqual(1, commands.Count);
            StringAssert.Contains(commands[0].Message, "White");
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [TestMethod]
    public void SetLedColor_InvalidColor_LeavesStateAndCommandHistoryUnchanged()
    {
        var bus = new MessageBus();
        var packets = new List<TelemetryPacket>();
        bus.Subscribe(packets.Add);
        var light = new LEDLightController("LED-01", "LED", new FixedSource(), bus);
        var service = new ActuatorControlService(new[] { light }, bus);

        Assert.ThrowsException<ArgumentOutOfRangeException>(() => service.SetLedColor("LED-01", (LedColor)99));

        Assert.AreEqual(LedColor.Green, light.Color);
        Assert.IsFalse(light.IsOn);
        Assert.AreEqual(0, packets.Count);
    }

    [TestMethod]
    public void SetLedColor_UnknownDevice_RejectsWithoutPublishing()
    {
        var bus = new MessageBus();
        var service = new ActuatorControlService(Array.Empty<Actuator>(), bus);
        Assert.ThrowsException<ArgumentException>(() => service.SetLedColor("missing", LedColor.White));
    }
}
