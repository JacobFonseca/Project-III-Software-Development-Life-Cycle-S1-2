/*
 * File: ActuatorFeedbackTests.cs
 * Author: Kadeema Wakha
 * Project: HydroFlow SCADA
 * Task: HF-109
 *
 * Tests plain-language actuator feedback and
 * LED intensity validation.
 */

using System;
using System.Globalization;
using HydroFlow.Controller;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hydroflow.Tests;

[TestClass]
public class ActuatorFeedbackTests
{
    // Exhaust fan feedback.
    [DataTestMethod]
    [DataRow(true, "Exhaust fan switched ON.")]
    [DataRow(false, "Exhaust fan switched OFF.")]
    public void ExhaustFan_ReturnsCorrectFeedback(
        bool isOn, string expected)
    {
        Assert.AreEqual(
            expected,
            ActuatorFeedback.GetPowerFeedback(
                "FAN-01", "Exhaust Fan", isOn));
    }

    // Water valve feedback.
    [DataTestMethod]
    [DataRow(true, "Water valve opened.")]
    [DataRow(false, "Water valve closed.")]
    public void WaterValve_ReturnsCorrectFeedback(
        bool isOn, string expected)
    {
        Assert.AreEqual(
            expected,
            ActuatorFeedback.GetPowerFeedback(
                "VLV-01", "Water Valve", isOn));
    }

    // pH dosing pump feedback.
    [DataTestMethod]
    [DataRow(true, "pH dosing pump switched ON.")]
    [DataRow(false, "pH dosing pump switched OFF.")]
    public void PHPump_ReturnsCorrectFeedback(
        bool isOn, string expected)
    {
        Assert.AreEqual(
            expected,
            ActuatorFeedback.GetPowerFeedback(
                "PHP-01", "pH Dosing Pump", isOn));
    }

    // Nutrient pump feedback.
    [DataTestMethod]
    [DataRow(true, "Nutrient pump switched ON.")]
    [DataRow(false, "Nutrient pump switched OFF.")]
    public void NutrientPump_ReturnsCorrectFeedback(
        bool isOn, string expected)
    {
        Assert.AreEqual(
            expected,
            ActuatorFeedback.GetPowerFeedback(
                "NUT-01", "Nutrient Pump", isOn));
    }

    // LED power feedback.
    [DataTestMethod]
    [DataRow(true, "LED lights switched ON.")]
    [DataRow(false, "LED lights switched OFF.")]
    public void LEDLights_ReturnCorrectFeedback(
        bool isOn, string expected)
    {
        Assert.AreEqual(
            expected,
            ActuatorFeedback.GetPowerFeedback(
                "LED-01", "LED Lights", isOn));
    }

    // Fallback for future or unknown devices.
    [DataTestMethod]
    [DataRow(true, "Test Device switched ON.")]
    [DataRow(false, "Test Device switched OFF.")]
    public void UnknownDevice_UsesDeviceName(
        bool isOn, string expected)
    {
        Assert.AreEqual(
            expected,
            ActuatorFeedback.GetPowerFeedback(
                "TEST-01", "Test Device", isOn));
    }

    // LED intensity feedback.
    [DataTestMethod]
    [DataRow(0.0, false,
        "LED intensity set to 0%. Lights are OFF.")]
    [DataRow(50.0, true,
        "LED intensity set to 50%. Lights are ON.")]
    [DataRow(100.0, true,
        "LED intensity set to 100%. Lights are ON.")]
    [DataRow(75.5, false,
        "LED intensity set to 75.5%. Lights are OFF.")]
    public void LEDIntensity_ReturnsCorrectFeedback(
        double setting, bool isOn, string expected)
    {
        CultureInfo originalCulture =
            CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture =
                CultureInfo.InvariantCulture;

            Assert.AreEqual(
                expected,
                ActuatorFeedback.GetIntensityFeedback(
                    setting, isOn));
        }
        finally
        {
            CultureInfo.CurrentCulture =
                originalCulture;
        }
    }

    // LED colour feedback.
    [DataTestMethod]
    [DataRow("Green", "LED colour changed to Green.")]
    [DataRow("White", "LED colour changed to White.")]
    public void LEDColor_ReturnsCorrectFeedback(
        string color, string expected)
    {
        Assert.AreEqual(
            expected,
            ActuatorFeedback.GetColorFeedback(color));
    }

    // Valid intensity values, including boundaries.
    [DataTestMethod]
    [DataRow(0.0)]
    [DataRow(0.01)]
    [DataRow(50.0)]
    [DataRow(99.99)]
    [DataRow(100.0)]
    public void ValidIntensity_IsAccepted(double setting)
    {
        Assert.IsTrue(
            ActuatorFeedback.IsValidIntensity(setting));
    }

    // Invalid intensity values.
    [DataTestMethod]
    [DataRow(-1.0)]
    [DataRow(-0.01)]
    [DataRow(100.01)]
    [DataRow(101.0)]
    [DataRow(double.NaN)]
    [DataRow(double.PositiveInfinity)]
    [DataRow(double.NegativeInfinity)]
    public void InvalidIntensity_IsRejected(double setting)
    {
        Assert.IsFalse(
            ActuatorFeedback.IsValidIntensity(setting));
    }
}