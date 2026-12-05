using System;
using HydroFlow.Core;

namespace HydroFlow.Controller
{
    public class PhAutomation
    {
        private const string PhSensorId = "PH-01";

        private const double LowThreshold = 5.5;
        private const double HighThreshold = 7.0;

        private readonly CommandInvoker _invoker;
        private readonly Actuator _pump;
        private readonly double _onSetting;

        private bool _manualOverride;
        private bool _runningOwnCommand;
        private bool _automaticDosing;

        public PhAutomation(
            IMessageBus bus,
            CommandInvoker invoker,
            Actuator pump,
            double onSetting = 50)
        {
            ArgumentNullException.ThrowIfNull(bus);

            _invoker = invoker ??
                throw new ArgumentNullException(nameof(invoker));

            _pump = pump ??
                throw new ArgumentNullException(nameof(pump));

            _onSetting = onSetting;

            bus.Subscribe(OnPacketReceived);
        }

        private void OnPacketReceived(TelemetryPacket packet)
        {
            // Detect manual commands from the operator.
            if (packet.Type == "Command" &&
                packet.DeviceId == _pump.DeviceId)
            {
                if (!_runningOwnCommand)
                {
                    _manualOverride = true;
                    _automaticDosing = false;
                }

                return;
            }

            // Only process pH sensor readings.
            if (packet.Type != "Sensor" ||
                packet.DeviceId != PhSensorId)
                return;

            // Stop automatic dosing outside the alarm range.
            if (packet.Value >= LowThreshold &&
                packet.Value <= HighThreshold)
            {
                if (_automaticDosing && _pump.IsOn)
                    RunCommand(false, 0);

                _automaticDosing = false;

                // Reset manual override at normal pH.
                if (packet.Value >= 5.8 &&
                    packet.Value <= 6.5)
                {
                    _manualOverride = false;
                }

                return;
            }

            // Respect the operator's manual commands.
            if (_manualOverride)
                return;

            // Low pH requires base dosing.
            if (packet.Value < LowThreshold)
            {
                RunPump(_onSetting);
            }

            // High pH requires acid dosing.
            else if (packet.Value > HighThreshold)
            {
                RunPump(-_onSetting);
            }
        }

        private void RunPump(double setting)
        {
            // Prevent duplicate commands.
            if (!_pump.IsOn || _pump.Setting != setting)
            {
                RunCommand(true, setting);
                _automaticDosing = true;
            }
        }

        private void RunCommand(bool on, double setting)
        {
            _runningOwnCommand = true;

            try
            {
                _invoker.Run(new ActuatorCommand(
                    _pump, on, setting));
            }
            finally
            {
                _runningOwnCommand = false;
            }
        }
    }
}