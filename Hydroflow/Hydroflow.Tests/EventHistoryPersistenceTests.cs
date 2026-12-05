/*
 * File: EventHistoryPersistenceTests.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-104
 *
 * Checks filtered history after reopening a database with events from different days.
 */

using HydroFlow.Core;
using HydroFlow.Logging;

namespace HydroFlow.Tests;

[TestClass]
public class EventHistoryPersistenceTests
{
    [TestMethod]
    public void ReadRecent_AfterRestart_FiltersBeforeLimitAndKeepsEventDates()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        var first = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        try
        {
            using (var logger = new SqliteTelemetryLogger(path))
            {
                for (int i = 0; i < 60; i++)
                {
                    logger.Log(new TelemetryPacket("LED-01", "Command", 0, "", first.AddDays(i), DeviceStatus.Normal, "action " + i));
                    logger.Log(new TelemetryPacket("WT-01", "Alarm", 28, "°C", first.AddDays(i), DeviceStatus.Alarm, "High temperature"));
                }
            }
            using var reopened = new SqliteTelemetryLogger(path);
            var commands = reopened.ReadRecent(50, "Command");
            Assert.AreEqual(50, commands.Count);
            Assert.AreEqual("action 59", commands[0].Message);
            Assert.AreEqual("action 10", commands[49].Message);
            Assert.AreEqual(first.AddDays(59), commands[0].Timestamp);
            Assert.IsTrue(commands.All(p => p.Type == "Command"));
            Assert.AreEqual(0, reopened.ReadRecent(50, "not-a-type").Count);
            Assert.AreEqual(120L, reopened.CountRows());
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }
}
