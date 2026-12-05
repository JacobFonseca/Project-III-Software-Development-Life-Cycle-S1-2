/*
 * File: SensorTrendPoint.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-99
 *
 * One timestamped sensor reading for a live trend.
 */
namespace HydroFlow.Controller.Dashboard;

public sealed record SensorTrendPoint(DateTime Timestamp, double Value);
