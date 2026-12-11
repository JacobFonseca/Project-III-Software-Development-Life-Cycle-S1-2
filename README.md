# HydroFlow SCADA
A SCADA/HMI desktop application that monitors and controls a simulated indoor vertical hydroponic farm.
Course project: CSCN72030 Project III (F26), Conestoga College. Team: TechHub.

## What it does
- Reads 7 simulated sensors and controls 5 simulated actuators (exhaust fan, water valve, LED lighting, pH dosing pump, nutrient pump). Every device reads a looping data file to simulate changing conditions.
- All devices talk through one **MessageBus** (Observer pattern). Devices are built by a **DeviceFactory** (Factory pattern). Dashboard switches and settings send commands to actuators (Command pattern).
- **SCADAController** checks readings against safe ranges and raises warnings and alarms.
- **Automations**: the fan turns on for high humidity, the valve refills a low reservoir, and the pH and nutrient pumps dose automatically. Manual operator overrides are respected.
- A **WPF dashboard (HMIDisplay)** has three tabs: Dashboard (coloured tiles, mini trend charts, alarm banner with Acknowledge/Dismiss), Controls (switches, LED colour and brightness, dosing settings) and Event history.
- **SQLiteLogger** stores every reading, alarm and command in a local SQLite database, and the Event history tab reads it back after a restart.

## Tech
C#, .NET (version pinned in `global.json`), WPF, SQLite, MSTest, GitHub Actions.

## Solution layout
```
HydroFlow.sln
 HydroFlow.Core        message types, MessageBus, Device/Sensor/Actuator, DeviceFactory, LoopingFileReader
 HydroFlow.Devices     the 7 sensors and 5 actuators (one folder per module)
 HydroFlow.Controller  SCADAController
 HydroFlow.Logging     SQLiteLogger
 HydroFlow.UI          WPF dashboard (HMIDisplay)
 HydroFlow.Tests       unit and integration tests
 data/                 one looping data file per device
 docs/                 working agreement, Sprint 1 contract, SRS, diagrams
```

## Build, run, test
Requires Visual Studio 2022 with the ".NET desktop development" workload and the SDK in `global.json`. Run these from the `Hydroflow` folder (the one containing `Hydroflow.sln`):
```
dotnet build
dotnet test
dotnet run --project HydroFlow.UI
```
Or open `Hydroflow/Hydroflow.sln` in Visual Studio, set `HydroFlow.UI` as the startup project and press F5.
Data files are copied to the output folder automatically. Settings are in `data/settings.txt` (line 1: polling interval in seconds, 0.2 to 2; `NutrientCooldownSeconds`: pause between automatic nutrient doses).

## Tests
About 433 MSTest tests (unit and integration) cover devices, the bus, the controller, the automations, the command pattern, the alarm tracker, SQLite logging and the dashboard view models. GitHub Actions runs them on every pull request.

## Demo controls
For demos, press **Ctrl+Shift+H** to open the host controls window and push a sensor to an out-of-range value (pH too high, humidity too high, water level low), then return to live data.

## Docs
`docs/` holds the working agreement notes, the usability test script and the notes for the UX fixes. The SRS and the UX test report are submitted separately.

## Team
| Name | Role | Module |
|---|---|---|
| Afsana Zaman | Project Leader | Climate, Device, MessageBus |
| Evangeline Singh | Quality Assurance Leader | Water Supply, Sensor, SCADAController |
| Kadeema Wakha | Software Architect | Water Chemistry, Actuator |
| Jacob Stekelenburg | System Engineer | Lighting and Integration, DeviceFactory, HMIDisplay, SQLiteLogger |

## How we work
Read `docs/WORKING_AGREEMENT.md`. Short version: one branch per Jira card, pull request into `main`, one teammate reviews, tests must pass.

## Sprints
| Sprint | Dates | Goal |
|---|---|---|
| 1 | Nov 2 to Nov 13 | Working MessageBus integrated across all devices |
| 2 | Nov 16 to Nov 27 | SQLite stores every message; basic dashboard works |
| 3 | Nov 30 to Dec 11 | Complete GUI, UX test, acceptance testing |
| Final | Dec 14 to Dec 15 | Documentation, test report, final demo (Dec 15) |
