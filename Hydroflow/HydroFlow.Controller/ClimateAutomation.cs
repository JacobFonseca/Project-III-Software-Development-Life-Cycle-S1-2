using System;
using HydroFlow.Core;

namespace HydroFlow.Controller
{
    public class ClimateAutomation
    {
        public const string HumidityId = "HUM-01";

        private readonly CommandInvoker _invoker;
        private readonly Actuator _fan;
        private readonly double _onSetting;

        // True while this class runs its own fan command, so it can tell its own commands from the operator's.
        private bool _runningOwnCommand;

        // True while humidity has an active Warning or Alarm.
        private bool _humidityHigh;

        // True when the operator switched the fan off during a humidity alert.
        // Automatic switching pauses until humidity is back to Normal.
        private bool _manualOverride;

        public ClimateAutomation(IMessageBus bus, CommandInvoker invoker, Actuator fan, double onSetting = 1200)
        {
            if (bus == null) throw new ArgumentNullException(nameof(bus));
            _invoker = invoker ?? throw new ArgumentNullException(nameof(invoker));
            _fan = fan ?? throw new ArgumentNullException(nameof(fan));
            _onSetting = onSetting;
            bus.Subscribe(OnPacket);
        }

        private void OnPacket(TelemetryPacket p)
        {
            // A fan command from someone else (the control panel) is the operator.
            if (p.Type == "Command" && p.DeviceId == _fan.DeviceId)
            {
                OnFanCommand();
                return;
            }

            if (p.Type != "Alarm" || p.DeviceId != HumidityId) return;

            _humidityHigh = p.Status != DeviceStatus.Normal;

            if (_humidityHigh)
            {
                if (!_fan.IsOn && !_manualOverride)
                    RunFan(true, _onSetting);
            }
            else
            {
                // Humidity is normal again, so automatic control resumes.
                _manualOverride = false;

                if (_fan.IsOn)
                    RunFan(false, 0);
            }
        }

        private void OnFanCommand()
        {
            if (_runningOwnCommand) return;

            // The operator switched the fan: switching it off during an alert pauses the automation.
            _manualOverride = _humidityHigh && !_fan.IsOn;
        }

        private void RunFan(bool on, double setting)
        {
            _runningOwnCommand = true;
            try
            {
                _invoker.Run(new ActuatorCommand(_fan, on, setting));
            }
            finally
            {
                _runningOwnCommand = false;
            }
        }
    }
}