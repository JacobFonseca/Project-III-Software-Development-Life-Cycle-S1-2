# Live trend handoff

Author: Jacob Fonseca
Task: HF-99

Dashboard sensor tiles keep at most 60 readings using SensorTrendBuffer and SensorTrendPoint in HydroFlow.Controller.Dashboard. These are live session samples, not invented history or a claim of 60 seconds. The sparkline uses timestamps on the horizontal axis. Each tile labels its time range, minimum, maximum and unit. It waits for two readings before drawing a line. An actuator, alarm or command cannot add a sensor trend point.

Evangeline can reuse each DashboardRow.TrendPoints snapshot and SensorSparkline for HF-114 rather than add another subscription or duplicate timer. HF-114's selected sensor view and threshold tooltips are not implemented by this card. Coordinate the handoff before those cards merge.

The history is deliberately bounded in memory and starts empty after restart. SQLite telemetry remains the durable log. UI rendering and accessibility still need the Windows visual check.
