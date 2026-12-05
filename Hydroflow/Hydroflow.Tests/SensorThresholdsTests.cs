using Microsoft.VisualStudio.TestTools.UnitTesting;
using HydroFlow.Controller;
using System.Globalization;

namespace Hydroflow.Tests
{
    [TestClass]
    public class SensorThresholdsTests
    {
        [TestMethod]
        public void PH_Thresholds_DisplayedCorrectly()
        {
            string result = SensorThresholds.GetDescription("PH-01");

            StringAssert.Contains(result, "pH Thresholds");
            StringAssert.Contains(result, "Warning: Below 5.8 or above 6.5");
            StringAssert.Contains(result, "Alarm: Below 5.5 or above 7");
        }

        [TestMethod]
        public void WaterTemperature_Thresholds_DisplayedCorrectly()
        {
            string result = SensorThresholds.GetDescription("WT-01");

            StringAssert.Contains(result, "Water Temperature Thresholds");
            StringAssert.Contains(result, "Warning: Above 25");
            StringAssert.Contains(result, "Alarm: Below 15 °C or above 27");
        }

        [TestMethod]
        public void WaterLevel_Thresholds_DisplayedCorrectly()
        {
            string result = SensorThresholds.GetDescription("WL-01");

            StringAssert.Contains(result, "Water Level Thresholds");
            StringAssert.Contains(result, "Warning: Below 40%");
            StringAssert.Contains(result, "Alarm: Below 30%");
        }

        [TestMethod]
        public void Humidity_Thresholds_DisplayedCorrectly()
        {
            string result = SensorThresholds.GetDescription("HUM-01");

            StringAssert.Contains(result, "Humidity Thresholds");
            StringAssert.Contains(result, "Warning: Above 70%");
            StringAssert.Contains(result, "Alarm: Above 75%");
        }

        [TestMethod]
        public void AirTemperature_Thresholds_DisplayedCorrectly()
        {
            string result = SensorThresholds.GetDescription("AIR-01");

            StringAssert.Contains(result, "Air Temperature Thresholds");
            StringAssert.Contains(result, "Warning: Above 26");
            StringAssert.Contains(result, "Alarm: Above 28");
        }

        [TestMethod]
        public void NutrientEC_Thresholds_DisplayedCorrectly()
        {
            string result = SensorThresholds.GetDescription("EC-01");

            StringAssert.Contains(result, "Nutrient EC Thresholds");
            StringAssert.Contains(result, "Warning: Below 1.5 or above 2.2");
            StringAssert.Contains(result, "Alarm: Below 1 or above 2.6");
        }

        [TestMethod]
        public void PARLight_NoThresholdsConfigured()
        {
            string result = SensorThresholds.GetDescription("PAR-01");

            StringAssert.Contains(result, "No thresholds configured.");
        }

        [TestMethod]
        public void Actuator_NoThresholdsConfigured()
        {
            string result = SensorThresholds.GetDescription("FAN-01");

            Assert.AreEqual(
                "No warning or alarm thresholds configured.",
                result);
        }

        [TestMethod]
        public void UnknownDevice_NoThresholdsConfigured()
        {
            string result = SensorThresholds.GetDescription("UNKNOWN");

            Assert.AreEqual(
                "No warning or alarm thresholds configured.",
                result);
        }
    }
}
