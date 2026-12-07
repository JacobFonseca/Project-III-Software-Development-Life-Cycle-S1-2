
using HydroFlow.Core;
using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hydroflow.Tests;

[TestClass]
public class AppSettingsTests
{
    private static string TempFile(string text)
    {
        string path = Path.GetTempFileName();
        File.WriteAllText(path, text);
        return path;
    }

    // Existing polling interval tests.

    [TestMethod]
    public void MissingFile_ReturnsDefault()
    {
        string path = Path.Combine(
            Path.GetTempPath(),
            "missing-" + Guid.NewGuid() + ".txt");

        Assert.AreEqual(
            1.0,
            AppSettings.ReadPollingSeconds(path),
            0.0001);
    }

    [TestMethod]
    public void ValidValue_IsUsed()
    {
        Assert.AreEqual(
            0.5,
            AppSettings.ReadPollingSeconds(TempFile("0.5")),
            0.0001);
    }

    [TestMethod]
    public void Garbage_ReturnsDefault()
    {
        Assert.AreEqual(
            1.0,
            AppSettings.ReadPollingSeconds(TempFile("abc")),
            0.0001);
    }

    [TestMethod]
    public void TooLarge_ReturnsDefault()
    {
        Assert.AreEqual(
            1.0,
            AppSettings.ReadPollingSeconds(TempFile("10")),
            0.0001);
    }

    [TestMethod]
    public void EmptyFile_ReturnsDefault()
    {
        Assert.AreEqual(
            1.0,
            AppSettings.ReadPollingSeconds(TempFile("")),
            0.0001);
    }

    // HF-12: Nutrient cooldown configuration tests.

    [TestMethod]
    public void NutrientCooldown_MissingFile_ReturnsDefault()
    {
        string path = Path.Combine(
            Path.GetTempPath(),
            "missing-" + Guid.NewGuid() + ".txt");

        Assert.AreEqual(
            30.0,
            AppSettings.ReadNutrientCooldownSeconds(path),
            0.0001);
    }

    [TestMethod]
    [DataRow(5.0)]
    [DataRow(15.0)]
    [DataRow(30.0)]
    [DataRow(60.0)]
    public void NutrientCooldown_ValidValue_IsUsed(
        double seconds)
    {
        string path = TempFile(
            FormattableString.Invariant(
                $"1\nNutrientCooldownSeconds={seconds}"));

        try
        {
            Assert.AreEqual(
                seconds,
                AppSettings.ReadNutrientCooldownSeconds(path),
                0.0001);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [DataRow("abc")]
    [DataRow("-10")]
    [DataRow("0")]
    [DataRow("NaN")]
    [DataRow("Infinity")]
    [DataRow("")]
    [DataRow("1e100")]
    public void NutrientCooldown_InvalidValue_ReturnsDefault(
        string value)
    {
        string path = TempFile(
            $"1\nNutrientCooldownSeconds={value}");

        try
        {
            Assert.AreEqual(
                30.0,
                AppSettings.ReadNutrientCooldownSeconds(path),
                0.0001);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void NutrientCooldown_MissingSetting_ReturnsDefault()
    {
        string path = TempFile("1");

        try
        {
            Assert.AreEqual(
                30.0,
                AppSettings.ReadNutrientCooldownSeconds(path),
                0.0001);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void NutrientCooldown_EmptyFile_ReturnsDefault()
    {
        string path = TempFile("");

        try
        {
            Assert.AreEqual(
                30.0,
                AppSettings.ReadNutrientCooldownSeconds(path),
                0.0001);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void NutrientCooldown_IgnoresCaseAndWhitespace()
    {
        string path = TempFile(
            "1\n nutrientcooldownseconds = 45 ");

        try
        {
            Assert.AreEqual(
                45.0,
                AppSettings.ReadNutrientCooldownSeconds(path),
                0.0001);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void PollingAndCooldown_CanBeConfiguredTogether()
    {
        string path = TempFile(
            "0.5\nNutrientCooldownSeconds=45");

        try
        {
            Assert.AreEqual(
                0.5,
                AppSettings.ReadPollingSeconds(path),
                0.0001);

            Assert.AreEqual(
                45.0,
                AppSettings.ReadNutrientCooldownSeconds(path),
                0.0001);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
